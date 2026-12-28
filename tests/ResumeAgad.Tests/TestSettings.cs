// The app draws on one thread, so the tests run one at a time too. When they ran at once on Windows, a PDF lost some letters.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
