using Mutagen.Bethesda;
using Mutagen.Bethesda.Skyrim;
using Mutagen.Bethesda.Synthesis;

if (args.Length == 0 || args[0] is "-h" or "--help")
{
    Console.WriteLine("Arniel’s Seat — Forward one Arniel drink marker placement from the official College patch.");
    Console.WriteLine("Run from a Skyrim Special Edition Synthesis group. See README.md for the required sources.");
    return args.Length == 0 ? 2 : 0;
}

return await SynthesisPipeline.Instance
    .AddPatch<ISkyrimMod, ISkyrimModGetter>(ArnielsSeatPatch.Apply)
    .SetTypicalOpen(GameRelease.SkyrimSE, "ArnielsSeat.esp")
    .Run(args);
