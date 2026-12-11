namespace ParkingApp.Data;

/// <summary>Podstawowe operacje CRUD dla obiektów zapisywanych w bazie.</summary>
public interface IRepository<T> where T : class
{
    List<T> GetAll();

    T? GetById(int id);

    /// <summary>Zapisuje nowy obiekt i nadaje mu Id z bazy.</summary>
    void Add(T item);

    void Update(T item);

    void Delete(int id);
}
