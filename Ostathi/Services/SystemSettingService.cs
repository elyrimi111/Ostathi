using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;

namespace Ostathi;

public class SystemSettingService
{
    private readonly AppDbContext _dbContext;

    public SystemSettingService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<List<SystemSetting>> GetAllAsync()
    {
        return await _dbContext.SystemSettings
            .AsNoTracking()
            .OrderBy(s => s.Id)
            .ToListAsync();
    }

    public async Task<SystemSetting?> GetByKeyAsync(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
            return null;

        var normalizedKey = key.Trim();
        return await _dbContext.SystemSettings
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Key == normalizedKey);
    }

    public async Task<string?> GetValueAsync(string key, string? defaultValue = null)
    {
        var setting = await GetByKeyAsync(key);
        return setting?.Value ?? defaultValue;
    }

    public async Task<bool> GetBoolAsync(string key, bool defaultValue = false)
    {
        var value = await GetValueAsync(key);
        if (string.IsNullOrWhiteSpace(value))
            return defaultValue;

        if (bool.TryParse(value, out var result))
            return result;

        return value.Trim() is "1" or "true" or "True" or "yes" or "Yes" or "مفعّل" or "مفعل";
    }

    public async Task<int> GetIntAsync(string key, int defaultValue = 0)
    {
        var value = await GetValueAsync(key);
        return int.TryParse(value, out var result) ? result : defaultValue;
    }

    public async Task SetValueAsync(string key, string value)
    {
        if (string.IsNullOrWhiteSpace(key))
            throw new ArgumentException("Setting key cannot be empty.", nameof(key));

        var normalizedKey = key.Trim();
        var existing = await _dbContext.SystemSettings
            .FirstOrDefaultAsync(s => s.Key == normalizedKey);

        if (existing == null)
        {
            var newSetting = new SystemSetting
            {
                Key = normalizedKey,
                Value = value ?? string.Empty
            };
            await _dbContext.SystemSettings.AddAsync(newSetting);
        }
        else
        {
            existing.Value = value ?? string.Empty;
            _dbContext.SystemSettings.Update(existing);
        }

        await _dbContext.SaveChangesAsync();
    }

    public async Task<bool> DeleteByKeyAsync(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
            return false;

        var normalizedKey = key.Trim();
        var existing = await _dbContext.SystemSettings
            .FirstOrDefaultAsync(s => s.Key == normalizedKey);

        if (existing == null)
            return false;

        _dbContext.SystemSettings.Remove(existing);
        await _dbContext.SaveChangesAsync();
        return true;
    }
}
