namespace GigLog.UnitTests.Fakes;

internal static class EntityIds
{
    /// <summary>Sets the private Id the database would normally assign.</summary>
    public static T WithId<T>(this T entity, int id)
        where T : class
    {
        typeof(T).GetProperty("Id")!.SetValue(entity, id);
        return entity;
    }
}
