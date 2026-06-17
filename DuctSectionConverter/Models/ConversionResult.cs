namespace DuctSectionConverter.Models
{
    public class ConversionResult
    {
        public int Width { get; set; }
        public int Height { get; set; }
        public double Area { get; set; }
        public double Diff { get; set; }
        public double DiffPercent { get; set; }

        public string SizeText => $"{Width} × {Height}";
        public string AreaText => Area >= 1000000
            ? $"{(Area / 1000000):F4} m²"
            : $"{Area:F0} mm²";

        public string DiffText => Diff >= 0
            ? $"+{DiffPercent:F1}%"
            : $"{DiffPercent:F1}%";

        public bool IsPositive => Diff >= 0;
    }
}
