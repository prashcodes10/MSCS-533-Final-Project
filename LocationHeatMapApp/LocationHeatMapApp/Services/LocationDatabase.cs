using SQLite;
using LocationHeatMapApp.Models;

namespace LocationHeatMapApp.Services;

public class LocationDatabase
{
    private SQLiteAsyncConnection? database;

    private async Task Init()
    {
        if (database != null)
            return;

        string dbPath = Path.Combine(FileSystem.AppDataDirectory, "locations.db3");

        database = new SQLiteAsyncConnection(dbPath);

        await database.CreateTableAsync<LocationPoint>();
    }

    public async Task SaveLocationAsync(LocationPoint point)
    {
        await Init();
        await database!.InsertAsync(point);
    }

    public async Task<List<LocationPoint>> GetLocationsAsync()
    {
        await Init();
        return await database!.Table<LocationPoint>().ToListAsync();
    }

    public async Task ClearAsync()
    {
        await Init();
        await database!.DeleteAllAsync<LocationPoint>();
    }
}