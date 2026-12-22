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
    private const string InvalidImage = "it is not a valid PNG or JPG image";

    private readonly IFrameworkLog log;
    private readonly bool reloadable;
    private readonly Dictionary<string, Sprite> cache = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> failed = new(StringComparer.OrdinalIgnoreCase);
    private float? pixelsPerUnit;

    public SpriteLibrary(IFrameworkLog log, bool reloadable = false)
    {
        this.log = log;
        this.reloadable = reloadable;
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

    public void Reload(string path)
    {
        failed.Remove(path);
        if (!cache.TryGetValue(path, out var sprite) || sprite == null)
        {
            return;
        }

        var bytes = ReadBytes(path);
        if (bytes.IsFailure)
        {
            log.Error($"Image {path} was not reloaded: {bytes.Error}");
            return;
        }

        var probe = NewTexture(path);
        var valid = ImageConversion.LoadImage(probe, bytes.Value, true);
        UnityEngine.Object.Destroy(probe);
        if (!valid)
        {
            log.Error($"Image {path} was not reloaded: {InvalidImage}");
            return;
        }

        var texture = sprite.texture;
        ImageConversion.LoadImage(texture, bytes.Value, false);
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;
        if (texture.width == Mathf.RoundToInt(sprite.rect.width) && texture.height == Mathf.RoundToInt(sprite.rect.height))
        {
            return;
        }

        cache[path] = CreateSprite(texture);
    }

    private Result<Sprite> Load(string path)
    {
        var bytes = ReadBytes(path);
        if (bytes.IsFailure)
        {
            return Result<Sprite>.Fail(bytes.Error!);
        }

        var texture = NewTexture(path);
        if (!ImageConversion.LoadImage(texture, bytes.Value, !reloadable))
        {
            UnityEngine.Object.Destroy(texture);
            return Result<Sprite>.Fail(InvalidImage);
        }

        return Result<Sprite>.Ok(CreateSprite(texture));
    }

    private static Result<byte[]> ReadBytes(string path)
    {
        try
        {
            return Result<byte[]>.Ok(File.ReadAllBytes(path));
        }
        catch (IOException exception)
        {
            return Result<byte[]>.Fail(exception.Message);
        }
        catch (UnauthorizedAccessException exception)
        {
            return Result<byte[]>.Fail(exception.Message);
        }
    }

    private static Texture2D NewTexture(string path) =>
        new(2, 2, TextureFormat.RGBA32, false)
        {
            name = Path.GetFileNameWithoutExtension(path),
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave
        };

    private Sprite CreateSprite(Texture2D texture)
    {
        var sprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, texture.width, texture.height),
            new Vector2(0.5f, 0.5f),
            PixelsPerUnit(),
            0,
            SpriteMeshType.FullRect);
        sprite.name = texture.name;
        sprite.hideFlags = HideFlags.HideAndDontSave;
        return sprite;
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
