namespace Medora.Api.Tests.Integration;

// Feito pra impedir que os testes de Schedule e Appointment rodem em paralelo, já que eles referenciam os mesmos dados
[CollectionDefinition(Name, DisableParallelization = true)]
public class SeedDevDatabaseCollection
{
    public const string Name = "SeedDevDatabase";
}
