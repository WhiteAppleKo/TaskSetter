using TaskSetter.Data.Definitions;

namespace TaskSetter.Logic.QuickUI;

/// <summary>IProgramCategories 구현. ProgramCategoryData를 직접 고친다.</summary>
public class ProgramCategories : IProgramCategories
{
    private const StringComparison NameComparison = StringComparison.CurrentCultureIgnoreCase;

    public ProgramCategories(ProgramCategoryData data)
    {
        Data = data;
    }

    public ProgramCategoryData Data { get; }

    public IReadOnlyList<string> Categories => Data.Categories.Select(c => c.Name).ToList();

    public IReadOnlyList<string> CategoriesOf(string appLink) =>
        Data.Categories.Where(c => IndexOf(c, appLink) >= 0).Select(c => c.Name).ToList();

    public IReadOnlyList<ProgramData> ProgramsOf(string category) => Find(category)?.Programs.ToList() ?? [];

    public bool AddCategory(string name)
    {
        name = name.Trim();
        if (name.Length == 0 || Find(name) != null)
            return false;

        Data.Categories.Add(new CategoryData(name));
        return true;
    }

    public bool RenameCategory(string name, string newName)
    {
        newName = newName.Trim();
        var category = Find(name);
        if (category == null || newName.Length == 0)
            return false;
        // 대소문자만 바꾸는 것은 된다.
        if (Find(newName) is { } other && other != category)
            return false;

        category.Name = newName;
        return true;
    }

    public void RemoveCategory(string name)
    {
        if (Find(name) is { } category)
            Data.Categories.Remove(category);
    }

    public void AddProgram(string category, ProgramData program)
    {
        if (Find(category) is { } found && !string.IsNullOrWhiteSpace(program.AppLink) && IndexOf(found, program.AppLink) < 0)
            found.Programs.Add(new ProgramData(program.Name, program.AppLink));
    }

    public void RemoveProgram(string category, string appLink)
    {
        if (Find(category) is { } found && IndexOf(found, appLink) is var index and >= 0)
            found.Programs.RemoveAt(index);
    }

    public IProgramCategories Copy()
    {
        var copy = new ProgramCategoryData();
        copy.Categories.AddRange(Data.Categories.Select(CopyOf));
        return new ProgramCategories(copy);
    }

    public void ReplaceWith(IProgramCategories edited)
    {
        if (edited.Data == Data)
            return;

        var categories = edited.Data.Categories.Select(CopyOf).ToList();
        Data.Categories.Clear();
        Data.Categories.AddRange(categories);
    }

    private static CategoryData CopyOf(CategoryData category)
    {
        var copy = new CategoryData(category.Name);
        copy.Programs.AddRange(category.Programs.Select(p => new ProgramData(p.Name, p.AppLink)));
        return copy;
    }

    private CategoryData? Find(string name) =>
        Data.Categories.FirstOrDefault(c => c.Name.Equals(name.Trim(), NameComparison));

    private static int IndexOf(CategoryData category, string appLink) =>
        category.Programs.FindIndex(p => p.AppLink.Equals(appLink.Trim(), StringComparison.OrdinalIgnoreCase));
}
