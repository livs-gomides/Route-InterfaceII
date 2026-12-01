namespace Route2.Models
{
    public class LocalItem
    {
        public Guid LocalID { get; set; }
        public string Name { get; set; } = string.Empty;
    }

    public class SubLocalItem
    {
        public Guid SubLocalID { get; set; }
        public Guid LocalID { get; set; }
        public string Name { get; set; } = string.Empty;
        public int FloorLevel { get; set; }
    }

    public class BeaconItem
    {
        public Guid BeaconID { get; set; }
        public Guid SubLocalID { get; set; }
        public string Uuid { get; set; } = string.Empty;
        public string MacAddress { get; set; } = string.Empty;
        public double CoordinateX { get; set; }
        public double CoordinateY { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class VoiceNavigationTarget
    {
        public LocalItem Local { get; set; } = new();
        public SubLocalItem SubLocal { get; set; } = new();
        public List<BeaconItem> Beacons { get; set; } = new();
    }
}