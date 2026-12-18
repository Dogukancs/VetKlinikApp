namespace VetKlinikApp.DTO
{
    public class MesaiGirdisi
    {
        public DayOfWeek Gun { get; set; }
        public bool Aktif { get; set; }

        public TimeSpan Baslangic { get; set; }
        public TimeSpan Bitis { get; set; }

    }
}
