using GearInventoryPacking.Infrastructure;
using InventoryPacking;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts => { /* add fonts if needed */ });

        string dbPath = Path.Combine(FileSystem.AppDataDirectory, "gear.db");

        // Ensure directory exists
        Directory.CreateDirectory(Path.GetDirectoryName(dbPath)!);

        builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlite($"Filename{dbPath}"));
        builder.Services.AddSingleton<MainPage>();


        return builder.Build();
    }
}
