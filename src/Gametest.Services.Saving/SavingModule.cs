using Gametest.Rules.Services;

namespace Gametest.Services.Saving;

/// <summary>The skeleton of the saving service of concept 16.2: a name, a subject and an answer to hello.</summary>
public sealed class SavingModule() : ServiceModule("saving", "The only one that writes state and condition to storage");
