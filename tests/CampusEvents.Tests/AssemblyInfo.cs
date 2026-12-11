using Xunit;

// tests run one at a time because the fixture clears sql connection pools
[assembly: CollectionBehavior(DisableTestParallelization = true)]
