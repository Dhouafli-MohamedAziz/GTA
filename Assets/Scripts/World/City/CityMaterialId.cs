namespace Tunisia.World.City
{
    /// Logical material slots for the procedural city. The editor material library
    /// creates one URP material per slot; generators only ever reference these ids.
    public enum M
    {
        // Walls (plaster / render tints seen in downtown Tunis)
        WallWhite, WallCream, WallSand, WallOchre, WallGrey, WallPeach,
        // Stone and concrete
        StoneTrim, StoneDark, ConcreteWhite, ConcreteGrey, ConcreteBrown,
        // Glazing
        Glass, GlassBlue, GlassBronze, GlassShop, Curtain,
        // Joinery
        FrameDark, FrameWhite, FrameAlu,
        // Persiennes (louvered shutters)
        ShutterBlue, ShutterGreen, ShutterWhite, ShutterBrown,
        // Shop roller shutters
        RollerGrey, RollerBlue, RollerGreen,
        // Iron work and doors
        Iron, Door, DoorBlue, DoorGreen,
        // Awnings and shop signs
        AwningGreen, AwningRed, AwningStripe, AwningBlue,
        SignGreen, SignRed, SignBlue, SignYellow, SignWhite,
        // Roofs and rooftop equipment
        Roof, RoofTile, AcUnit, Tank, Metal, SolarPanel,
        // Ground
        Asphalt, Sidewalk, Curb, Marking, Cobble, Plaza, Grass, Soil,
        // Vegetation
        Bark, Foliage, PalmFrond, PalmTrunk,
        // Clock tower and fountain
        TowerGranite, TowerFrame, Gold, Dial, Hands, Water, Spray, FountainStone,
        // Street furniture
        LampPost, LampGlass, FlagRed, TrafficLight, TrafficRed, TrafficGreen, Bench,
        // Landmark stone
        CathedralStone, GateStone,
        Count
    }
}
