namespace Mass.Domain.Desktop.Models;

public class PageModel<T>
{

    public T[] Items { get; set; } = [];

    public int TotalPage { get; set; }

}
