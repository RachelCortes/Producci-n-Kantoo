namespace Kantoo.Models
{
    public class WeeklySummaryModel
    {
        public int TotalTareasCompletadas { get; set; }
        public double TotalHorasTrabajadas { get; set; } 
        public List<TaskModel> TareasCompletadas { get; set; } = new();
    }
}