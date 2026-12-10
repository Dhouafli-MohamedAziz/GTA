using System.Collections.Generic;

namespace Tunisia.World.City
{
    /// Architectural families observed on Avenue Habib Bourguiba and the Ville Européenne
    /// (Google Street View survey, Place du 14 Janvier → Bab Bhar).
    public enum Arch
    {
        Colonial,     // 1900-1930 Haussmann / Beaux-Arts blocks: tall French windows, persiennes, iron balconies
        ArtDeco,      // 1930-1950 white deco: punched windows, sill grooves, stepped parapets
        Modernist,    // 1960-1980 white concrete grids, slab bands, fins, AC units everywhere
        Brutalist,    // brown banded concrete, ribbon windows (ministries, Banque de Tunisie)
        GlassTower,   // dark curtain-wall offices
        HotelAfrica,  // blue glass tower with white frame
        Medina,       // whitewashed houses, studded blue doors, wooden window grilles
        Canopy,       // building=roof: slab on columns
    }

    [System.Serializable]
    public sealed class Palette
    {
        public M Wall, Trim, Shutter, Frame, Glass, Roller, Door, Roof;

        // Tunis's Ville Européenne is overwhelmingly whitewashed with blue persiennes: ~70% white.
        static readonly M[] ColonialWalls = { M.WallWhite, M.WallWhite, M.WallWhite, M.WallWhite, M.WallWhite, M.WallCream, M.WallSand };
        static readonly M[] DecoWalls = { M.WallWhite, M.WallWhite, M.WallWhite, M.WallCream };
        static readonly M[] ModernWalls = { M.ConcreteWhite, M.ConcreteWhite, M.WallWhite, M.ConcreteGrey };
        static readonly M[] MedinaWalls = { M.WallWhite, M.WallWhite, M.WallWhite, M.WallCream, M.WallOchre };
        static readonly M[] Shutters = { M.ShutterBlue, M.ShutterBlue, M.ShutterBlue, M.ShutterBlue, M.ShutterBlue, M.ShutterBlue, M.ShutterGreen, M.ShutterWhite };
        static readonly M[] Rollers = { M.RollerGrey, M.RollerGrey, M.RollerBlue, M.RollerGreen };
        static readonly M[] MedinaDoors = { M.DoorBlue, M.DoorBlue, M.DoorGreen, M.Door };

        public static readonly M[] Awnings = { M.AwningGreen, M.AwningRed, M.AwningStripe, M.AwningBlue, M.AwningGreen };
        public static readonly M[] Signs = { M.SignGreen, M.SignRed, M.SignBlue, M.SignYellow, M.SignWhite };

        public static Palette For(Arch a, CityRng rng)
        {
            var p = new Palette
            {
                Shutter = rng.Pick(Shutters), Roller = rng.Pick(Rollers), Roof = M.Roof,
                Frame = rng.Chance(0.6f) ? M.FrameWhite : M.FrameDark, Glass = M.Glass, Door = M.Door, Trim = M.StoneTrim
            };
            switch (a)
            {
                case Arch.Colonial:
                    p.Wall = rng.Pick(ColonialWalls);
                    p.Trim = p.Wall == M.WallWhite ? M.StoneTrim : M.WallWhite;
                    break;
                case Arch.ArtDeco:
                    p.Wall = rng.Pick(DecoWalls); p.Trim = M.WallGrey; p.Frame = M.FrameDark;
                    break;
                case Arch.Modernist:
                    p.Wall = rng.Pick(ModernWalls); p.Trim = M.ConcreteGrey; p.Frame = M.FrameAlu;
                    break;
                case Arch.Brutalist:
                    p.Wall = M.ConcreteBrown; p.Trim = M.ConcreteBrown; p.Frame = M.FrameDark; p.Glass = M.GlassBronze;
                    break;
                case Arch.GlassTower:
                    p.Wall = M.ConcreteGrey; p.Trim = M.FrameDark; p.Frame = M.FrameDark; p.Glass = M.Glass;
                    break;
                case Arch.HotelAfrica:
                    p.Wall = M.ConcreteWhite; p.Trim = M.ConcreteWhite; p.Frame = M.FrameWhite; p.Glass = M.GlassBlue;
                    break;
                case Arch.Medina:
                    p.Wall = rng.Pick(MedinaWalls); p.Trim = M.WallWhite; p.Door = rng.Pick(MedinaDoors);
                    p.Shutter = rng.Chance(0.75f) ? M.ShutterBlue : M.ShutterGreen;
                    break;
                default:
                    p.Wall = M.ConcreteGrey;
                    break;
            }
            return p;
        }
    }

    [System.Serializable]
    public sealed class StyleParams
    {
        public float BayW, WinW, WinH, Sill, Recess, GroundH, FloorH, Parapet, CorniceH, CorniceOut;
        public float AcChance, ShutterChance, BalconyChance;

        public static StyleParams For(Arch a)
        {
            switch (a)
            {
                case Arch.Colonial: return new StyleParams { BayW = 3.4f, WinW = 1.15f, WinH = 2.25f, Sill = 0.55f, Recess = 0.22f, GroundH = 4.6f, FloorH = 3.6f, Parapet = 0.9f, CorniceH = 0.6f, CorniceOut = 0.5f, AcChance = 0.12f, ShutterChance = 0.85f, BalconyChance = 0.35f };
                case Arch.ArtDeco: return new StyleParams { BayW = 3.5f, WinW = 1.45f, WinH = 1.65f, Sill = 0.95f, Recess = 0.16f, GroundH = 4.2f, FloorH = 3.3f, Parapet = 1.1f, CorniceH = 0.32f, CorniceOut = 0.18f, AcChance = 0.3f, ShutterChance = 0.6f, BalconyChance = 0.1f };
                case Arch.Modernist: return new StyleParams { BayW = 3.2f, WinW = 2.2f, WinH = 1.5f, Sill = 0.9f, Recess = 0.12f, GroundH = 4.2f, FloorH = 3.1f, Parapet = 1.0f, CorniceH = 0.4f, CorniceOut = 0.45f, AcChance = 0.45f, ShutterChance = 0.5f, BalconyChance = 0.15f };
                case Arch.Brutalist: return new StyleParams { BayW = 3.0f, WinW = 2.75f, WinH = 1.35f, Sill = 1.05f, Recess = 0.45f, GroundH = 4.4f, FloorH = 3.3f, Parapet = 0.4f, CorniceH = 1.0f, CorniceOut = 0.7f, AcChance = 0.2f, ShutterChance = 0f, BalconyChance = 0f };
                case Arch.GlassTower:
                case Arch.HotelAfrica: return new StyleParams { BayW = 1.6f, WinW = 1.5f, WinH = 3.2f, Sill = 0f, Recess = 0f, GroundH = 5.0f, FloorH = 3.3f, Parapet = 1.4f, CorniceH = 0.5f, CorniceOut = 0.2f, AcChance = 0f, ShutterChance = 0f, BalconyChance = 0f };
                case Arch.Medina: return new StyleParams { BayW = 3.6f, WinW = 0.8f, WinH = 1.0f, Sill = 1.3f, Recess = 0.2f, GroundH = 3.4f, FloorH = 3.0f, Parapet = 0.55f, CorniceH = 0f, CorniceOut = 0f, AcChance = 0.08f, ShutterChance = 0.8f, BalconyChance = 0f };
                default: return new StyleParams { BayW = 4f, WinW = 1f, WinH = 1f, Sill = 1f, Recess = 0f, GroundH = 4f, FloorH = 3.5f, Parapet = 0f, CorniceH = 0f, CorniceOut = 0f };
            }
        }
    }

    public sealed class BuildingSpec
    {
        public long Seed;
        public string Name;
        public List<UnityEngine.Vector2> Poly;
        public Arch Style;
        public int Floors;          // including the ground floor
        public StyleParams P;
        public Palette Pal;
        public bool[] Street;       // edge faces a street → shopfronts and full detail
        public bool[] Party;        // edge touches a neighbour → blind wall
        public bool Landmark;
        /// Ground floor is an arcade (Avenue de France, Rue Charles de Gaulle, Rue de Rome).
        public bool Arcade;

        public float Height => P.GroundH + (Floors - 1) * P.FloorH;

        public BuildingRecord ToRecord() => new BuildingRecord
        {
            Seed = Seed, Name = Name, Poly = Poly.ToArray(), Style = Style, Floors = Floors, Pal = Pal,
            Street = Street, Party = Party, Landmark = Landmark, Arcade = Arcade
        };
    }

    /// Compact, serialisable description of a building. Full-detail geometry is regenerated
    /// from it on demand (streaming), so only silhouettes and colliders live in the scene.
    [System.Serializable]
    public sealed class BuildingRecord
    {
        public long Seed;
        public string Name;
        public UnityEngine.Vector2[] Poly;
        public Arch Style;
        public int Floors;
        public Palette Pal;
        public bool[] Street;
        public bool[] Party;
        public bool Landmark;
        public bool Arcade;

        public BuildingSpec ToSpec() => new BuildingSpec
        {
            Seed = Seed, Name = Name, Poly = new List<UnityEngine.Vector2>(Poly), Style = Style, Floors = Floors,
            P = StyleParams.For(Style), Pal = Pal, Street = Street, Party = Party, Landmark = Landmark, Arcade = Arcade
        };
    }
}
