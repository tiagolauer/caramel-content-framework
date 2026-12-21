using System;
using System.Collections.Generic;
using System.IO;
using CaramelContentFramework.Core.Results;
using CaramelContentFramework.Infrastructure;
using UnityEngine;

namespace CaramelContentFramework.Runtime;

public sealed class SpriteLibrary
{
    private const float FallbackPixelsPerUnit = 16f;
    private const InventoryItemType ReferenceItem = InventoryItemType.Wood;

    private readonly IFrameworkLog log;
    private readonly Dictionary<string, Sprite> cache = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> failed = new(StringComparer.OrdinalIgnoreCase);
    private float? pixelsPerUnit;

    public SpriteLibrary(IFrameworkLog log)
    {
        this.log = log;
    }

    public Sprite? Get(string path)
    {
        if (cache.TryGetValue(path, out var cached) && cached != null)
        {
            return cached;
        }

        if (failed.Contains(path))
        {
            return null;
        }

        var loaded = Load(path);
        if (loaded.IsFailure)
        {
            failed.Add(path);
            log.Error($"Image {path} cannot be used: {loaded.Error}");
            return null;
        }

        cache[path] = loaded.Value;
        return loaded.Value;
    }

    private Result<Sprite> Load(string path)
    {
        byte[] bytes;
        try
        {
            bytes = File.ReadAllBytes(path);
        }
        catch (IOException exception)
        {
            return Result<Sprite>.Fail(exception.Message);
        }
        catch (UnauthorizedAccessException exception)
        {
            return Result<Sprite>.Fail(exception.Message);
        }

        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false)
        {
            name = Path.GetFileNameWithoutExtension(path),
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave
        };
        if (!ImageConversion.LoadImage(texture, bytes, true))
        {
            UnityEngine.Object.Destroy(texture);
            return Result<Sprite>.Fail("it is not a valid PNG or JPG image");
        }

        var sprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, texture.width, texture.height),
            new Vector2(0.5f, 0.5f),
            PixelsPerUnit(),
            0,
            SpriteMeshType.FullRect);
        sprite.name = texture.name;
        sprite.hideFlags = HideFlags.HideAndDontSave;
        return Result<Sprite>.Ok(sprite);
    }

    private float PixelsPerUnit()
    {
        if (pixelsPerUnit is not null)
        {
            return pixelsPerUnit.Value;
        }

        var reference = ItemDatabase.Instance != null ? ItemDatabase.Instance.GetItemData(ReferenceItem) : null;
        if (reference == null || reference.icon == null)
        {
            return FallbackPixelsPerUnit;
        }

        pixelsPerUnit = reference.icon.pixelsPerUnit;
        return pixelsPerUnit.Value;
    }
}
