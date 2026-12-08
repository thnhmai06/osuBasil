using Basil.Shared.Structures.Data;

namespace Basil.Shared.Tests;

public sealed class ConcurrentSetTests
{
	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Source", "ConcurrentSet contract")]
	public void AddRemoveContainsClear_ManageMembershipAndCount()
	{
		var set = new ConcurrentSet<string>();

		set.Should().BeEmpty();
		set.Count.Should().Be(0);

		set.Add("alice").Should().BeTrue();
		set.Add("alice").Should().BeFalse();
		set.Add("bob").Should().BeTrue();

		set.Count.Should().Be(2);
		set.Contains("alice").Should().BeTrue();
		set.Contains("charlie").Should().BeFalse();

		set.Remove("alice").Should().BeTrue();
		set.Remove("alice").Should().BeFalse();
		set.Contains("alice").Should().BeFalse();
		set.Count.Should().Be(1);

		set.Clear();
		set.Count.Should().Be(0);
		set.Should().BeEmpty();
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Source", "ConcurrentSet contract")]
	public void UnionWithAndExceptWith_ModifySetProperly()
	{
		var set = new ConcurrentSet<int>();
		set.UnionWith([1, 2, 2, 3]);

		set.Should().BeEquivalentTo([1, 2, 3]);

		set.ExceptWith([2, 4, 2]);
		set.Should().BeEquivalentTo([1, 3]);
	}

	[Theory]
	[Trait("Technique", "EP")]
	[Trait("Source", "ISet<T>.IntersectWith contract")]
	[InlineData(new[] { 1, 2, 3 }, new[] { 2, 3, 4 }, new[] { 2, 3 })]
	[InlineData(new[] { 1, 2 }, new[] { 3, 4 }, new int[0])]
	[InlineData(new[] { 1, 2 }, new[] { 1, 1, 2, 3 }, new[] { 1, 2 })]
	[InlineData(new int[0], new[] { 1, 2 }, new int[0])]
	public void IntersectWith_KeepsOnlySharedElements(int[] initial, int[] other, int[] expected)
	{
		var set = new ConcurrentSet<int>();
		set.UnionWith(initial);

		set.IntersectWith(other);

		set.Should().BeEquivalentTo(expected);
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Source", "ISet<T>.SymmetricExceptWith contract")]
	public void SymmetricExceptWith_UniqueOther_KeepsElementsInExactlyOneSet()
	{
		var set = new ConcurrentSet<int>();
		set.UnionWith([1, 2, 3]);

		set.SymmetricExceptWith([2, 3, 4]);

		set.Should().BeEquivalentTo([1, 4]);
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Source", "Microsoft Learn ISet<T>.SymmetricExceptWith")]
	[Trait("Finding", "F-U2-02")]
	public void SymmetricExceptWith_DuplicateElementsInOther_AreIgnored()
	{
		var set = new ConcurrentSet<int>();
		set.UnionWith([1, 2]);

		set.SymmetricExceptWith([2, 2]);

		set.Should().BeEquivalentTo([1]);
	}

	[Theory]
	[Trait("Technique", "EP")]
	[Trait("Source", "IReadOnlySet<T> contract")]
	[InlineData(new int[0], new int[0], true, true, false, false, false, true)]
	[InlineData(new[] { 1, 2 }, new[] { 1, 2 }, true, true, false, false, true, true)]
	[InlineData(new[] { 1, 2 }, new[] { 1, 2, 3 }, true, false, true, false, true, false)]
	[InlineData(new[] { 1, 2, 3 }, new[] { 1, 2 }, false, true, false, true, true, false)]
	[InlineData(new[] { 1, 2 }, new[] { 2, 3 }, false, false, false, false, true, false)]
	[InlineData(new[] { 1, 2 }, new[] { 3, 4 }, false, false, false, false, false, false)]
	public void SetPredicates_MatchIReadOnlySetContract(
		int[] initial,
		int[] other,
		bool isSubset,
		bool isSuperset,
		bool isProperSubset,
		bool isProperSuperset,
		bool overlaps,
		bool setEquals)
	{
		var set = new ConcurrentSet<int>();
		set.UnionWith(initial);

		set.IsSubsetOf(other).Should().Be(isSubset);
		set.IsSupersetOf(other).Should().Be(isSuperset);
		set.IsProperSubsetOf(other).Should().Be(isProperSubset);
		set.IsProperSupersetOf(other).Should().Be(isProperSuperset);
		set.Overlaps(other).Should().Be(overlaps);
		set.SetEquals(other).Should().Be(setEquals);
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Source", "ConcurrentSet concurrency contract")]
	public async Task ConcurrentMutationsAndToArrayEnumeration_PreserveDisjointOwnership()
	{
		var set = new ConcurrentSet<int>();
		const int workerCount = 4;
		const int itemsPerWorker = 250;
		using var startGate = new Barrier(workerCount + 1);

		var writers = Enumerable.Range(0, workerCount)
			.Select(worker => Task.Factory.StartNew(() =>
			{
				startGate.SignalAndWait(TestContext.Current.CancellationToken);
				var offset = worker * itemsPerWorker;
				for (var i = 0; i < itemsPerWorker; i++)
					set.Add(offset + i);
				for (var i = 0; i < itemsPerWorker; i += 2)
					set.Remove(offset + i);
			}, TestContext.Current.CancellationToken, TaskCreationOptions.LongRunning, TaskScheduler.Default))
			.ToArray();

		var reader = Task.Factory.StartNew(() =>
		{
			startGate.SignalAndWait(TestContext.Current.CancellationToken);
			var total = 0;
			for (var i = 0; i < 50; i++)
				total += set.ToArray().Length;
			return total;
		}, TestContext.Current.CancellationToken, TaskCreationOptions.LongRunning, TaskScheduler.Default);

		await Task.WhenAll([.. writers, reader]);

		set.Count.Should().Be(workerCount * (itemsPerWorker / 2));
		set.Should().OnlyContain(item => item % 2 == 1);
	}
}
