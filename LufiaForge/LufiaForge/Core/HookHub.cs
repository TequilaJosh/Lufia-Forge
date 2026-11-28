using LufiaForge.Core.Maps;

namespace LufiaForge.Core;

// lufia 1: shared hook points. a few places in the game's code are wanted by more than one of lufia forge's patches
// (the mini map and the cave's floor counter both need vblank right after the sprite upload, the mini map and the emote
// bubble both need the end of the field's sprite builder). only one JSL fits in the 4 bytes there, so the place gets a
// small hand-off routine instead and every patch takes a slot in it:
//   site:  JSL hub
//   hub:   JSL slot 0 .. JSL slot 5   (an empty slot calls the RTL at the end)
//          the 4 bytes the site had   (the game's own two instructions)
//          RTL
// every patch routine there already ends with the site's two instructions and leaves the registers as it found them,
// so it can be called from a slot as it is. both places' instructions only set A and $3E, running them again is harmless.
// a site holding a JSL into lufia forge's own patch space gets moved into slot 0 when the hub goes in (projects that
// had the cave or the emotes before). a JSL anywhere else is some other hack's code: the hub stays out of it and
// CanAttach says no
public static class HookHub
{
    public sealed record Point(string Name, int Site, byte[] Original, int SpaceId);

    public static readonly Point VBlank = new("vblank after the sprite upload ($00:8249)", 0x00249, new byte[] { 0x64, 0x3E, 0xA5, 0xA3 }, 48);
    public static readonly Point SpritesBuilt = new("the end of the field's sprite builder ($01:A3D3)", 0x0A3D3, new byte[] { 0xA9, 0xFF, 0x85, 0x3E }, 49);

    public const int Slots = 6;
    private static readonly byte[] Magic = "LFHB"u8.ToArray();
    private const byte Version = 1;
    // block: magic, version, the site's offset (low byte, to tell the hubs apart), then the code
    private const int CodeAt = 6, OriginalAt = CodeAt + Slots * 4, RetAt = OriginalAt + 5, BlockSize = RetAt + 1;

    private static int FileOffset(int snes) => (snes >> 16 & 0x7F) * 0x8000 + (snes & 0x7FFF);
    private static int SnesAddress(int file) => (file / 0x8000 | 0x80) << 16 | (file % 0x8000 | 0x8000);
    private static int Target(RomBuffer rom, int at) => rom.ReadByte(at + 1) | rom.ReadByte(at + 2) << 8 | rom.ReadByte(at + 3) << 16;
    private static bool Matches(RomBuffer rom, int at, byte[] bytes) => at >= 0 && at + bytes.Length <= rom.Length && rom.ReadBytes(at, bytes.Length).AsSpan().SequenceEqual(bytes);

    public enum State { Original, Hub, OurHook, Foreign }

    public static State StateOf(RomBuffer rom, Point point)
    {
        if (rom.IsLufia2 || point.Site + 4 > rom.Length) return State.Foreign;
        if (Matches(rom, point.Site, point.Original)) return State.Original;
        if (rom.ReadByte(point.Site) != 0x22) return State.Foreign;
        if (HubAt(rom, point) >= 0) return State.Hub;
        return InOurSpace(rom, FileOffset(Target(rom, point.Site))) ? State.OurHook : State.Foreign;
    }

    // true when a patch can hook in here (the game's bytes, our hub, or one of our own patches' hooks)
    public static bool CanAttach(RomBuffer rom, Point point) => StateOf(rom, point) != State.Foreign;

    // the hub's block (file offset) or -1
    private static int HubAt(RomBuffer rom, Point point)
    {
        if (rom.ReadByte(point.Site) != 0x22) return -1;
        int block = FileOffset(Target(rom, point.Site)) - CodeAt;
        return block >= 0 && Matches(rom, block, Magic) && rom.ReadByte(block + 5) == (byte)point.Site ? block : -1;
    }

    // code lufia forge put in the expanded part (a patch block in its space table)
    private static bool InOurSpace(RomBuffer rom, int file)
    {
        if (rom.Length < MapWriter.ExpandedSize || file < 0 || file >= rom.Length) return false;
        return ExpansionSpace.Load(rom).Entries.Any(e => e.Kind == ExpansionSpace.Kind.Patch && file >= e.Start && file < e.End);
    }

    // the routines (snes addresses) called at the point: the hub's slots, or the one hook sitting there by itself
    public static List<int> Targets(RomBuffer rom, Point point)
    {
        var list = new List<int>();
        int hub = HubAt(rom, point);
        if (hub >= 0)
        {
            int ret = SnesAddress(hub + RetAt);
            for (int s = 0; s < Slots; s++) { int t = Target(rom, hub + CodeAt + s * 4); if (t != ret) list.Add(t); }
        }
        else if (StateOf(rom, point) == State.OurHook) list.Add(Target(rom, point.Site));
        return list;
    }

    public static bool Has(RomBuffer rom, Point point, int targetSnes) => Targets(rom, point).Contains(targetSnes);

    // puts a routine (snes address) on the point. the hub goes in first if it isn't there yet. throws when some other
    // hack's code holds the point (check CanAttach) or every slot is taken
    public static void Attach(RomBuffer rom, Point point, int targetSnes)
    {
        var state = StateOf(rom, point);
        if (state == State.Foreign) throw new InvalidOperationException($"Another hack's code is at {point.Name}, so nothing more can hook in there.");
        if (Has(rom, point, targetSnes)) return;
        int hub = state == State.Hub ? HubAt(rom, point) : Install(rom, point, state == State.OurHook ? Target(rom, point.Site) : -1);
        int ret = SnesAddress(hub + RetAt);
        for (int s = 0; s < Slots; s++)
        {
            int at = hub + CodeAt + s * 4;
            if (Target(rom, at) != ret) continue;
            WriteJsl(rom, at, targetSnes);
            return;
        }
        throw new InvalidOperationException($"All {Slots} places at {point.Name} are taken.");
    }

    // takes off every routine whose address is in [fromFile, toFile) (a patch's whole block). with nothing left the
    // game's bytes go back and the hub's block is freed. a hook sitting there by itself (no hub) in that range: the
    // game's bytes go back too
    public static void DetachRange(RomBuffer rom, Point point, int fromFile, int toFile)
    {
        bool Mine(int snes) { int f = FileOffset(snes); return f >= fromFile && f < toFile; }
        int hub = HubAt(rom, point);
        if (hub < 0)
        {
            if (rom.ReadByte(point.Site) == 0x22 && Mine(Target(rom, point.Site))) rom.WriteBytes(point.Site, point.Original);
            return;
        }
        int ret = SnesAddress(hub + RetAt);
        bool any = false;
        for (int s = 0; s < Slots; s++)
        {
            int at = hub + CodeAt + s * 4, t = Target(rom, at);
            if (t == ret) continue;
            if (Mine(t)) WriteJsl(rom, at, ret); else any = true;
        }
        if (any) return;
        rom.WriteBytes(point.Site, point.Original);
        var space = ExpansionSpace.Load(rom);
        space.Free(hub);
        space.Save();
    }

    // takes off the routines in the patch block that holds file offset blockFile (as the space table has it)
    public static void DetachBlock(RomBuffer rom, Point point, int blockFile)
    {
        var entry = rom.Length >= MapWriter.ExpandedSize ? ExpansionSpace.Load(rom).Entries.FirstOrDefault(e => blockFile >= e.Start && blockFile < e.End) : null;
        if (entry != null) DetachRange(rom, point, entry.Start, entry.End);
        else DetachRange(rom, point, blockFile, blockFile + 1);
    }

    // the hub's block, its slots empty (or the hook that was there in slot 0), and the site pointed at it
    private static int Install(RomBuffer rom, Point point, int keep)
    {
        if (rom.Length < MapWriter.ExpandedSize) rom.Expand(MapWriter.ExpandedSize);
        var space = ExpansionSpace.Load(rom);
        int block = space.AllocateInOneBank(BlockSize, ExpansionSpace.Kind.Patch, point.SpaceId);
        space.Save();
        rom.WriteBytes(block, Magic);
        rom.WriteByte(block + 4, Version);
        rom.WriteByte(block + 5, (byte)point.Site);
        int ret = SnesAddress(block + RetAt);
        for (int s = 0; s < Slots; s++) WriteJsl(rom, block + CodeAt + s * 4, s == 0 && keep >= 0 ? keep : ret);
        rom.WriteBytes(block + OriginalAt, point.Original);
        rom.WriteByte(block + OriginalAt + 4, 0x6B);   // RTL
        rom.WriteByte(block + RetAt, 0x6B);            // RTL (empty slots)
        WriteJsl(rom, point.Site, SnesAddress(block + CodeAt));
        return block;
    }

    private static void WriteJsl(RomBuffer rom, int at, int snes) =>
        rom.WriteBytes(at, new[] { (byte)0x22, (byte)snes, (byte)(snes >> 8), (byte)(snes >> 16) });
}
