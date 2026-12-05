using OntologyPlayground.Application.Ports;
using OntologyPlayground.Domain.Guided;

namespace OntologyPlayground.Application.Tests.Fakes;

internal sealed class FakeWalkthroughRepository(Walkthrough? walkthrough) : IWalkthroughRepository
{
    public Walkthrough? Find(string sampleId) => walkthrough;
}
