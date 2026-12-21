using Mutagen.Bethesda;
using Noggog;
using System.Buffers.Binary;
using System.Security.Cryptography;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Cache;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using Mutagen.Bethesda.Synthesis;

internal static class ArnielsSeatPatch
{
    private static readonly FormKey Marker = FormKey.Factory("21705B:AI Overhaul.esp");
    private static readonly FormKey Parent = FormKey.Factory("01380F:Skyrim.esm");
    private static readonly FormKey Location = FormKey.Factory("01EB74:Skyrim.esm");
    private static readonly FormKey BaseObject = FormKey.Factory("0F9966:Skyrim.esm");
    private static readonly FormKey Owner = FormKey.Factory("01F259:Skyrim.esm");
    private static readonly ModKey Author = ModKey.FromNameAndExtension("JKs CoW - ICOW - AI Overhaul Patch.esp");
    private const string Original = "6e26db5664c02dc88c9d69205a2ea1d4bb35d7a984f272da68c29bdad101470e";
    private const string Corrected = "06bb5a348469cd67f875fcc630c5ad067751cad18ef26cc28d72f8d92df15c0b";

    private static string PlacementDigest(IPlacedObjectGetter record)
    {
        var p = record.Placement ?? throw new InvalidOperationException("Marker has no placement.");
        var axes = new[] { p.Position.X, p.Position.Y, p.Position.Z, p.Rotation.X, p.Rotation.Y, p.Rotation.Z };
        Span<byte> bytes = stackalloc byte[24];
        for (var i = 0; i < axes.Length; i++)
            BinaryPrimitives.WriteInt32LittleEndian(bytes[(i*4)..], BitConverter.SingleToInt32Bits(axes[i]));
        return Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    }

    private static ICellGetter? FindCell(ISkyrimModGetter mod) => mod.Cells.SelectMany(block => block.SubBlocks)
        .SelectMany(block => block.Cells).SingleOrDefault(cell => cell.FormKey == Parent);

    private static IPlacedObjectGetter? PersistentMarker(ICellGetter? cell) =>
        cell?.Persistent.OfType<IPlacedObjectGetter>().SingleOrDefault(r => r.FormKey == Marker);

    internal static void Apply(IPatcherState<ISkyrimMod, ISkyrimModGetter> state)
    {
        var mods = state.LoadOrder.ListedOrder.Where(x => x.Enabled && x.Mod is not null).Select(x => x.Mod!).ToArray();
        IPlacedObjectGetter SourceMarker(ModKey source)
        {
            var mod = mods.SingleOrDefault(m => m.ModKey == source)
                ?? throw new InvalidOperationException($"Missing enabled source {source}.");
            return PersistentMarker(FindCell(mod)) ?? throw new InvalidOperationException($"Expected persistent marker in {source}.");
        }
        var ai = SourceMarker(Marker.ModKey);
        const string sourceHash = "26abfe3a16d1aa9e18f948a487c37c7e717fdb61b799b30b1652882773e3bc65";
        var authorPath = Path.Combine(state.DataFolderPath.ToString(), Author.FileName.String);
        using (var input = File.OpenRead(authorPath))
            if (!Convert.ToHexString(SHA256.HashData(input)).Equals(sourceHash, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Deploy the reviewed official optional College ESP from file 680926.");
        using var authorMod = SkyrimMod.CreateFromBinaryOverlay(authorPath, SkyrimRelease.SkyrimSE);
        var enabled = mods.Select(m => m.ModKey).ToHashSet();
        if (!authorMod.ModHeader.MasterReferences.All(master => enabled.Contains(master.Master)))
            throw new InvalidOperationException("Enable the official optional plugin's master mods before forwarding its placement.");
        var authored = PersistentMarker(FindCell(authorMod)) ?? throw new InvalidOperationException("Missing official persistent source marker.");
        if (ai.IsDeleted || authored.IsDeleted || !ai.LocationReference.IsNull || PlacementDigest(ai) != Original ||
            authored.LocationReference.FormKeyNullable != Location || PlacementDigest(authored) != Corrected)
            throw new InvalidOperationException("The AI Overhaul marker or the official compatibility placement changed.");
        var markerContext = state.LinkCache.ResolveContext<IPlacedObject, IPlacedObjectGetter>(Marker);
        var cellContext = state.LinkCache.ResolveContext<ICell, ICellGetter>(Parent);
        var localCell = FindCell(state.PatchMod);
        var localMarker = state.PatchMod.EnumerateMajorRecords().OfType<IPlacedObjectGetter>().SingleOrDefault(x => x.FormKey == Marker);
        var winner = localMarker ?? markerContext.Record;
        var winningParent = localCell ?? cellContext.Record;
        var originMod = markerContext.ModKey == state.PatchMod.ModKey ? (ISkyrimModGetter)state.PatchMod : mods.SingleOrDefault(m => m.ModKey == markerContext.ModKey);
        if (originMod is null || PersistentMarker(FindCell(originMod)) is null ||
            (localMarker is not null && PersistentMarker(localCell) is null) ||
            winningParent.IsDeleted || winningParent.Location.FormKeyNullable != Location ||
            winner.IsDeleted || winner.Base.FormKey != BaseObject || winner.Owner.FormKeyNullable != Owner ||
            (winner.MajorRecordFlagsRaw & 0x400) == 0)
            throw new InvalidOperationException("Unexpected marker location, group, ownership, base, flags or winning cell.");
        var digest = PlacementDigest(winner);
        if (digest == Corrected && winner.LocationReference.FormKeyNullable == Location) return;
        if (digest != Original || !winner.LocationReference.IsNull)
            throw new InvalidOperationException("A different mod chose another placement or location. Review this marker before applying a correction.");

        // Obtain the winning parent first so that an earlier source cannot replace its cell header.
        var cell = cellContext.GetOrAddAsOverride(state.PatchMod);
        if (localCell is null && (cell.Persistent.Count != 0 || cell.Temporary.Count != 0))
            throw new InvalidOperationException("The parent override would copy unrelated children.");
        if (!CellMixIn.Equals(winningParent, cell, new Cell.TranslationMask(true) { Persistent = false, Temporary = false }))
            throw new InvalidOperationException("The target cell header differs from its winner.");
        var overrideMarker = cell.Persistent.OfType<IPlacedObject>().SingleOrDefault(x => x.FormKey == Marker);
        if (overrideMarker is null)
        {
            var copy = winner.DeepCopy();
            cell.Persistent.Add(copy);
            overrideMarker = copy;
        }
        var before = winner.DeepCopy();
        overrideMarker.LocationReference.SetTo(authored.LocationReference.FormKey);
        overrideMarker.Placement = authored.Placement!.DeepCopy();
        if (PlacementDigest(overrideMarker) != Corrected || overrideMarker.LocationReference.FormKeyNullable != Location ||
            !PlacedObjectMixIn.Equals(before, overrideMarker, new PlacedObject.TranslationMask(true)
            { LocationReference = false, Placement = new Placement.TranslationMask(false, false) }))
            throw new InvalidOperationException("Unexpected change outside the marker's location and placement.");
    }
}
