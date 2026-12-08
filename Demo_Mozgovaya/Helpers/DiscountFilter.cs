namespace Demo_Mozgovaya.Helpers
{
    /// <summary>
    /// Класс для фильтрации по размеру скидки
    /// </summary>
    public class DiscountFilter
    {
        public string Name { get; set; }
        public bool IsSelected { get; set; }

        public decimal Min { get; set; }
        public decimal? Max { get; set; }
    }
}