namespace SMBMod.Pico8;

/// <summary>The functions built into the console.</summary>
public enum P8Function : byte
{
    Cls, Pset, Pget, Rectfill, Rect, Line, Circ, Circfill, Spr, Sspr, Oval, Ovalfill, Rrect, Rrectfill, Map, Tline, Print,
    Color, Cursor, Camera, Clip, Pal, Palt, Fillp, Mget, Mset, Fget, Fset, Sget, Sset, Btn, Btnp, Rnd, Srand, Flr, Ceil,
    Abs, Sgn, Sqrt, Sin, Cos, Atan2, Min, Max, Mid, Band, Bor, Bxor, Bnot, Shl, Shr, Lshr, Rotl, Rotr, Tostr, Tostring,
    Tonum, Chr, Ord, Sub, Split, Add, Del, Deli, Count, All, Foreach, Next, INext, Pairs, Ipairs, Type, Time, Stat, Sfx,
    Music, Flip, Menuitem, Extcmd, Cstore, Serial, Load, Run, Reload, Printh, Setmetatable, Getmetatable, Rawget, Rawset,
    Rawequal, Rawlen, Select, Unpack, Pack, Assert, Error, Peek, Poke, Peek2, Poke2, Peek4, Poke4, Memcpy, Memset,
    Cartdata, Dget, Dset, Stop, Reset, Trace, Holdframe, Cocreate, Coresume, Costatus, Yield, UpdateButtons, SetFps,
    SetDrawSlice, MarkCpu, MapDisplay, Nothing,
}

internal static class P8Library
{
    /// <summary>Every global a cartridge starts with.</summary>
    public static readonly (string Name, P8Function Id)[] Functions =
    [
        ("cls", P8Function.Cls), ("pset", P8Function.Pset), ("pget", P8Function.Pget), ("rectfill", P8Function.Rectfill),
        ("rect", P8Function.Rect), ("line", P8Function.Line), ("circ", P8Function.Circ), ("circfill", P8Function.Circfill),
        ("spr", P8Function.Spr), ("sspr", P8Function.Sspr), ("oval", P8Function.Oval), ("ovalfill", P8Function.Ovalfill),
        ("rrect", P8Function.Rrect), ("rrectfill", P8Function.Rrectfill), ("map", P8Function.Map), ("tline", P8Function.Tline),
        ("print", P8Function.Print), ("color", P8Function.Color), ("cursor", P8Function.Cursor), ("camera", P8Function.Camera),
        ("clip", P8Function.Clip), ("pal", P8Function.Pal), ("palt", P8Function.Palt), ("fillp", P8Function.Fillp),
        ("mget", P8Function.Mget), ("mset", P8Function.Mset), ("fget", P8Function.Fget), ("fset", P8Function.Fset),
        ("sget", P8Function.Sget), ("sset", P8Function.Sset), ("btn", P8Function.Btn), ("btnp", P8Function.Btnp), ("rnd", P8Function.Rnd),
        ("srand", P8Function.Srand), ("flr", P8Function.Flr), ("ceil", P8Function.Ceil), ("abs", P8Function.Abs), ("sgn", P8Function.Sgn),
        ("sqrt", P8Function.Sqrt), ("sin", P8Function.Sin), ("cos", P8Function.Cos), ("atan2", P8Function.Atan2), ("min", P8Function.Min),
        ("max", P8Function.Max), ("mid", P8Function.Mid), ("band", P8Function.Band), ("bor", P8Function.Bor), ("bxor", P8Function.Bxor),
        ("bnot", P8Function.Bnot), ("shl", P8Function.Shl), ("shr", P8Function.Shr), ("lshr", P8Function.Lshr), ("rotl", P8Function.Rotl),
        ("rotr", P8Function.Rotr), ("tostr", P8Function.Tostr), ("tostring", P8Function.Tostring), ("tonum", P8Function.Tonum),
        ("chr", P8Function.Chr), ("ord", P8Function.Ord), ("sub", P8Function.Sub), ("split", P8Function.Split), ("add", P8Function.Add),
        ("del", P8Function.Del), ("deli", P8Function.Deli), ("count", P8Function.Count), ("all", P8Function.All),
        ("foreach", P8Function.Foreach), ("next", P8Function.Next), ("inext", P8Function.INext), ("pairs", P8Function.Pairs),
        ("ipairs", P8Function.Ipairs), ("type", P8Function.Type), ("time", P8Function.Time), ("stat", P8Function.Stat),
        ("sfx", P8Function.Sfx), ("music", P8Function.Music), ("flip", P8Function.Flip), ("menuitem", P8Function.Menuitem),
        ("extcmd", P8Function.Extcmd), ("cstore", P8Function.Cstore), ("serial", P8Function.Serial), ("load", P8Function.Load),
        ("run", P8Function.Run), ("reload", P8Function.Reload), ("printh", P8Function.Printh), ("setmetatable", P8Function.Setmetatable),
        ("getmetatable", P8Function.Getmetatable), ("rawget", P8Function.Rawget), ("rawset", P8Function.Rawset),
        ("rawequal", P8Function.Rawequal), ("rawlen", P8Function.Rawlen), ("select", P8Function.Select), ("unpack", P8Function.Unpack),
        ("pack", P8Function.Pack), ("assert", P8Function.Assert), ("error", P8Function.Error), ("peek", P8Function.Peek),
        ("poke", P8Function.Poke), ("peek2", P8Function.Peek2), ("poke2", P8Function.Poke2), ("peek4", P8Function.Peek4),
        ("poke4", P8Function.Poke4), ("memcpy", P8Function.Memcpy), ("memset", P8Function.Memset), ("cartdata", P8Function.Cartdata),
        ("dget", P8Function.Dget), ("dset", P8Function.Dset), ("stop", P8Function.Stop), ("reset", P8Function.Reset),
        ("trace", P8Function.Trace), ("holdframe", P8Function.Holdframe), ("cocreate", P8Function.Cocreate),
        ("coresume", P8Function.Coresume), ("costatus", P8Function.Costatus), ("yield", P8Function.Yield), ("mapdraw", P8Function.Map),
        ("t", P8Function.Time), ("_update_buttons", P8Function.UpdateButtons), ("_set_fps", P8Function.SetFps),
        ("set_draw_slice", P8Function.SetDrawSlice), ("_mark_cpu", P8Function.MarkCpu), ("_map_display", P8Function.MapDisplay),
    ];
}
