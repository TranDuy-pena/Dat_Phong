namespace WebApplication4.Models
{
    public class RoomFeatureMap

    {
        public int RoomId { get; set; }
        public int FeatureId { get; set; }

        // Navigation properties
        public virtual Room? Room { get; set; }
        public virtual RoomFeature? Feature { get; set; }
    }
}