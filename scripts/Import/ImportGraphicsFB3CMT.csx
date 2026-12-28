// Texture packer by Samuel Roy
// Uses code from https://github.com/mfascia/TexturePacker
// Modified by NERS for UMP usage

// Modified by SpaD_Overolls for use with UMP for Frickbear's 3
#load "ImportGraphicsFB3CMTOriginManagement.csx"

using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using System.Text.Json;
using System.Linq;
using System.Text;
using UndertaleModLib.Util;
using ImageMagick;

EnsureDataLoaded();

static List<MagickImage> imagesToCleanup = new();
bool importAsSprite = true;
Regex sprFrameRegex = new(@"^(.+?)(?:_(\d+))$", RegexOptions.Compiled);
string importFolder = CheckValidity();
var spriteOrigins = LoadAllOrigins(importFolder);

bool noMasksForBasicRectangles = Data.IsVersionAtLeast(2022, 9);

//bool applyTextureGroups = Environment.GetEnvironmentVariable("CMT_EMBED_SPRITES") == "False";
bool applyTextureGroups = false;
string defaultOriginPreset = Environment.GetEnvironmentVariable("CMT_DEFAULT_ORIGIN_PRESET") ?? "topleft";
string modKey = Environment.GetEnvironmentVariable("DATALIB_MOD_KEY") ?? "";

bool isCompiling = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("CMT_COMPILING_FOR_G3M"));

// dont need this when compiling
if (isCompiling)
    return;

string packDir = Path.Combine(ExePath, "Packager");

try
{
    Directory.CreateDirectory(packDir);

    string sourcePath = importFolder;
    string searchPattern = "*.png";
    string outName = Path.Combine(packDir, "atlas.txt");
    int textureSize = 2048;
    int PaddingValue = 2;
    bool debug = false;
    Packer packer = new Packer();
    packer.Process(sourcePath, searchPattern, textureSize, PaddingValue, debug, applyTextureGroups);
    packer.SaveAtlasses(outName);

    int lastTextPage = Data.EmbeddedTextures.Count - 1;
    int lastTextPageItem = Data.TexturePageItems.Count - 1;

    bool bboxMasks = Data.IsVersionAtLeast(2024, 6);
    Dictionary<UndertaleSprite, Node> maskNodes = new();

    string prefix = outName.Replace(Path.GetExtension(outName), "");
    int atlasCount = 0;
    foreach (Atlas atlas in packer.Atlasses)
    {
        string atlasName = Path.Combine(packDir, $"{prefix}{atlasCount:000}.png");
        using MagickImage atlasImage = TextureWorker.ReadBGRAImageFromFile(atlasName);
        IPixelCollection<byte> atlasPixels = atlasImage.GetPixels();

        UndertaleEmbeddedTexture texture = new();
        texture.Name = new UndertaleString($"Texture {++lastTextPage}");
        texture.TextureData.Image = GMImage.FromMagickImage(atlasImage).ConvertToPng();
        Data.EmbeddedTextures.Add(texture);
        
        //                     ABOUT TEXTURE GROUPS!
        // While this script does mark textures as being from different groups,
        // it doesn't actually generate new extrnal files, so the textures
        // end up being embedded into data.win anyway.
        //
        // I think it could be possible to make this work, however it
        // most likely will not work with either G3M or sFB3m, making it
        // exclusive to manual installation, which is rather unfortunate.
        //
        //                                                 :kanaglad:
        //                                                        - Spa
        UndertaleTextureGroupInfo targetTexGroup = null;
        // commented out because all it does is BREAK THINGS
        /*if (applyTextureGroups && !string.IsNullOrEmpty(atlas.TextureGroup))
        {
            targetTexGroup = Data.TextureGroupInfo?.ByName(atlas.TextureGroup);
            if (targetTexGroup != null && !targetTexGroup.TexturePages.Any(x => x.Resource == texture))
            {
                targetTexGroup.TexturePages.Add(new UndertaleResourceById<UndertaleEmbeddedTexture, UndertaleChunkTXTR>(texture));
            }
        }*/
        
        foreach (Node n in atlas.Nodes)
        {
            if (n.Texture != null)
            {
                UndertaleTexturePageItem texturePageItem = new();
                texturePageItem.Name = new UndertaleString($"PageItem {++lastTextPageItem}");
                texturePageItem.SourceX = (ushort)n.Bounds.X;
                texturePageItem.SourceY = (ushort)n.Bounds.Y;
                texturePageItem.SourceWidth = (ushort)n.Bounds.Width;
                texturePageItem.SourceHeight = (ushort)n.Bounds.Height;
                texturePageItem.TargetX = (ushort)n.Texture.TargetX;
                texturePageItem.TargetY = (ushort)n.Texture.TargetY;
                texturePageItem.TargetWidth = (ushort)n.Bounds.Width;
                texturePageItem.TargetHeight = (ushort)n.Bounds.Height;
                texturePageItem.BoundingWidth = (ushort)n.Texture.BoundingWidth;
                texturePageItem.BoundingHeight = (ushort)n.Texture.BoundingHeight;
                texturePageItem.TexturePage = texture;
                
                Data.TexturePageItems.Add(texturePageItem);
                
                string stripped = Path.GetFileNameWithoutExtension(n.Texture.Source);
                bool isMaze = n.Texture.IsMazeTexture;

                SpriteType spriteType = SpriteType.Sprite;

                if (spriteType == SpriteType.Sprite)
                {
                    string spriteName;
                    string spriteNameOrig;
                    int frame = 0;
                    try
                    {
                        var spriteParts = sprFrameRegex.Match(stripped);
                        if (spriteParts.Success)
                        {
                            spriteName = spriteParts.Groups[1].Value;
                            Int32.TryParse(spriteParts.Groups[2].Value, out frame);
                        }
                        else
                        {
                            spriteName = stripped;
                            frame = 0;
                        }
                        
                        // store original sprite name
                        spriteNameOrig = spriteName;
                        
                        // PREFIX STUFF
                        string typePrefix = n.Texture.TextureGroup switch
                        {
                            "Renders" => "FB_",
                            "ConceptArt" => "CA_",
                            _ => "s"
                        };
                        
                        // technically there will be problems with files like
                        // "sun_0.png" being treated like already prefixed
                        // however this is something people will have to avoid themselves
                        if (!spriteName.StartsWith(typePrefix))
                        {
                            string fPrefix = string.IsNullOrEmpty(modKey) ? "" : $"{modKey}_";
                            
                            spriteName = $"{typePrefix}{fPrefix}{spriteName}";
                        }
                    }
                    catch (Exception e)
                    {
                        ScriptMessage($"Error: Image {stripped} has an invalid name. Skipping...");
                        continue;
                    }

                    UndertaleSprite.TextureEntry texentry = new();
                    texentry.Texture = texturePageItem;

                    UndertaleSprite sprite = Data.Sprites.ByName(spriteName);
                    if (sprite is null)
                    {
                        UndertaleString spriteUTString = Data.Strings.MakeString(spriteName);
                        UndertaleSprite newSprite = new();
                        newSprite.Name = spriteUTString;
                        newSprite.Width = (uint)n.Texture.BoundingWidth;
                        newSprite.Height = (uint)n.Texture.BoundingHeight;
                        
                        // split logic for textures/sprites
                        // because FB3 expects 3D textures to take up the entire texture page
                        newSprite.MarginLeft = isMaze ? 0 : n.Texture.TargetX;
                        newSprite.MarginTop = isMaze ? 0 : n.Texture.TargetY;
                        
                        if (isMaze)
                        {
                            newSprite.MarginRight = (int)newSprite.Width - 1;
                            newSprite.MarginBottom = (int)newSprite.Height - 1;
                        }
                        else
                        {
                            newSprite.MarginRight = n.Texture.TargetX + n.Bounds.Width - 1;
                            newSprite.MarginBottom = n.Texture.TargetY + n.Bounds.Height - 1;
                        }
                        
                        // parse and apply origin
                        int ox = 0;
                        int oy = 0;
                        
                        if (spriteOrigins.TryGetValue(spriteName, out JsonElement originElem) ||
                            spriteOrigins.TryGetValue(spriteNameOrig, out originElem))
                        {
                            (ox, oy) = ResolveOrigin(originElem, (int)newSprite.Width, (int)newSprite.Height);
                        }
                        else
                        {
                            string targetPreset = defaultOriginPreset;
                            
                            if (n.Texture.TextureGroup == "Default")
                            {
                                if (spriteName.Contains("Tile_"))
                                    targetPreset = "topleft";
                                
                                if (spriteName.Contains("Jumpscare_"))
                                    targetPreset = "center";
                            }
                            
                            (ox, oy) = ResolveOrigin(targetPreset, (int)newSprite.Width, (int)newSprite.Height);
                        }
                        
                        newSprite.OriginX = ox;
                        newSprite.OriginY = oy;
                        
                        if (frame > 0)
                        {
                            for (int i = 0; i < frame; i++)
                                newSprite.Textures.Add(null);
                        }

                        if (!noMasksForBasicRectangles ||
                            newSprite.SepMasks is not (UndertaleSprite.SepMaskType.AxisAlignedRect or UndertaleSprite.SepMaskType.RotatedRect))
                        {
                            maskNodes.Add(newSprite, n);
                        }

                        newSprite.Textures.Add(texentry);
                        Data.Sprites.Add(newSprite);
                        
                        // texture groups // commented out bcos useless
                        /*if (targetTexGroup != null && !targetTexGroup.Sprites.Any(x => x.Resource == newSprite))
                        {
                            targetTexGroup.Sprites.Add(new UndertaleResourceById<UndertaleSprite, UndertaleChunkSPRT>(newSprite));
                        }*/
                        
                        continue;
                    }
                    
                    // update sprite's texture group if its not a new sprite
                    // commented out bcos useless
                    /*if (targetTexGroup != null && !targetTexGroup.Sprites.Any(x => x.Resource == sprite))
                    {
                        targetTexGroup.Sprites.Add(new UndertaleResourceById<UndertaleSprite, UndertaleChunkSPRT>(sprite));
                    }*/
                    
                    if (frame > sprite.Textures.Count - 1)
                    {
                        while (frame > sprite.Textures.Count - 1)
                        {
                            sprite.Textures.Add(texentry);
                        }
                        continue;
                    }

                    sprite.Textures[frame] = texentry;

                    uint oldWidth = sprite.Width, oldHeight = sprite.Height;
                    sprite.Width = (uint)n.Texture.BoundingWidth;
                    sprite.Height = (uint)n.Texture.BoundingHeight;
                    bool changedSpriteDimensions = (oldWidth != sprite.Width || oldHeight != sprite.Height);

                    bool grewBoundingBox = false;
                    bool fullImageBbox = sprite.BBoxMode == 1;
                    
                    // split logic again
                    int marginLeft = 0;
                    int marginRight = (int)sprite.Width - 1;
                    int marginTop = 0;
                    int marginBottom = (int)sprite.Height - 1;
                    
                    if (!isMaze)
                    {
                        marginLeft = fullImageBbox ? 0 : n.Texture.TargetX;
                        marginRight = fullImageBbox ? ((int)sprite.Width - 1) : (n.Texture.TargetX + n.Bounds.Width - 1);
                        marginTop = fullImageBbox ? 0 : n.Texture.TargetY;
                        marginBottom = fullImageBbox ? ((int)sprite.Height - 1) : (n.Texture.TargetY + n.Bounds.Height - 1);
                    }
                    
                    if (marginLeft < sprite.MarginLeft)
                    {
                        sprite.MarginLeft = marginLeft;
                        grewBoundingBox = true;
                    }
                    if (marginTop < sprite.MarginTop)
                    {
                        sprite.MarginTop = marginTop;
                        grewBoundingBox = true;
                    }
                    if (marginRight > sprite.MarginRight)
                    {
                        sprite.MarginRight = marginRight;
                        grewBoundingBox = true;
                    }
                    if (marginBottom > sprite.MarginBottom)
                    {
                        sprite.MarginBottom = marginBottom;
                        grewBoundingBox = true;
                    }

                    if (!noMasksForBasicRectangles || 
                        sprite.SepMasks is not (UndertaleSprite.SepMaskType.AxisAlignedRect or UndertaleSprite.SepMaskType.RotatedRect) || 
                        sprite.CollisionMasks.Count > 0)
                    {
                        if ((bboxMasks && grewBoundingBox) || 
                            (sprite.SepMasks is UndertaleSprite.SepMaskType.Precise && sprite.CollisionMasks.Count == 0) || 
                            (!bboxMasks && changedSpriteDimensions))
                        {
                            maskNodes[sprite] = n;
                        }
                    }
                }
            }
        }

        foreach ((UndertaleSprite maskSpr, Node maskNode) in maskNodes)
        {
            maskSpr.CollisionMasks.Clear();
            maskSpr.CollisionMasks.Add(maskSpr.NewMaskEntry(Data));
            (int maskWidth, int maskHeight) = maskSpr.CalculateMaskDimensions(Data);
            int maskStride = ((maskWidth + 7) / 8) * 8;

            BitArray maskingBitArray = new BitArray(maskStride * maskHeight);
            for (int y = 0; y < maskHeight && y < maskNode.Bounds.Height; y++)
            {
                for (int x = 0; x < maskWidth && x < maskNode.Bounds.Width; x++)
                {
                    IMagickColor<byte> pixelColor = atlasPixels.GetPixel(x + maskNode.Bounds.X, y + maskNode.Bounds.Y).ToColor();
                    if (bboxMasks)
                    {
                        maskingBitArray[(y * maskStride) + x] = (pixelColor.A > 0);
                    }
                    else
                    {
                        maskingBitArray[((y + maskNode.Texture.TargetY) * maskStride) + x + maskNode.Texture.TargetX] = (pixelColor.A > 0);
                    }
                }
            }
            BitArray tempBitArray = new BitArray(maskingBitArray.Length);
            for (int i = 0; i < maskingBitArray.Length; i += 8)
            {
                for (int j = 0; j < 8; j++)
                {
                    tempBitArray[j + i] = maskingBitArray[-(j - 7) + i];
                }
            }

            int numBytes = maskingBitArray.Length / 8;
            byte[] bytes = new byte[numBytes];
            tempBitArray.CopyTo(bytes, 0);
            for (int i = 0; i < bytes.Length; i++)
                maskSpr.CollisionMasks[0].Data[i] = bytes[i];
        }
        maskNodes.Clear();

        atlasCount++;
    }
}
finally
{
    foreach (MagickImage img in imagesToCleanup)
    {
        img.Dispose();
    }
    
    if (Directory.Exists(packDir))
        Directory.Delete(packDir, true);
}

public class TextureInfo
{
    public string Source;
    public int Width;
    public int Height;
    public int TargetX;
    public int TargetY;
    public int BoundingWidth;
    public int BoundingHeight;
    public MagickImage Image;
    
    public string TextureGroup;
    public bool IsMazeTexture;
}

public enum SpriteType
{
    Sprite,
    Background,
    Font,
    Unknown
}


public enum SplitType
{
    Horizontal,
    Vertical,
}

public enum BestFitHeuristic
{
    Area,
    MaxOneAxis,
}

public struct Rect
{
    public int X { get; set; }
    public int Y { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
}

public class Node
{
    public Rect Bounds;
    public TextureInfo Texture;
    public SplitType SplitType;
}

public class Atlas
{
    public int Width;
    public int Height;
    public List<Node> Nodes;
    
    public string TextureGroup;
}

public class Packer
{
    public List<TextureInfo> SourceTextures;
    public StringWriter Log;
    public StringWriter Error;
    public int Padding;
    public int AtlasSize;
    public bool DebugMode;
    public BestFitHeuristic FitHeuristic;
    public List<Atlas> Atlasses;

    public Packer()
    {
        SourceTextures = new List<TextureInfo>();
        Log = new StringWriter();
        Error = new StringWriter();
    }

    public void Process(string _SourceDir, string _Pattern, int _AtlasSize, int _Padding, bool _DebugMode, bool _ApplyTextureGroups)
    {
        Padding = _Padding;
        AtlasSize = _AtlasSize;
        DebugMode = _DebugMode;
        ScanForTextures(_SourceDir, _Pattern);
        
        Atlasses = new List<Atlas>();
        
        // handle maze textures separately
        var mazeTextures = SourceTextures.Where(t => t.IsMazeTexture).ToList();
        foreach (var mazeTex in mazeTextures)
        {
            Atlas atlas = new Atlas
            {
                Width = mazeTex.Width,
                Height = mazeTex.Height,
                TextureGroup = mazeTex.TextureGroup
            };
            LayoutAtlas(new List<TextureInfo> { mazeTex }, atlas);
            Atlasses.Add(atlas);
        }
        
        var regularTextures = SourceTextures.Where(t => !t.IsMazeTexture).ToList();
        var textureGroups = _ApplyTextureGroups ? regularTextures.GroupBy(t => t.TextureGroup) 
            : regularTextures.GroupBy(t => (string)null);
        
        // normal sprites
        foreach (var group in textureGroups)
        {
            List<TextureInfo> textures = group.ToList();
            while (textures.Count > 0)
            {
                Atlas atlas = new Atlas();
                atlas.Width = _AtlasSize;
                atlas.Height = _AtlasSize;
                atlas.TextureGroup = group.Key;
                
                List<TextureInfo> leftovers = LayoutAtlas(textures, atlas);
                if (leftovers.Count == 0)
                {
                    while (leftovers.Count == 0)
                    {
                        atlas.Width /= 2;
                        atlas.Height /= 2;
                        leftovers = LayoutAtlas(textures, atlas);
                    }
                    if (atlas.Width == 0)
                    {
                        atlas.Width = 1;
                    }
                    else
                    {
                        atlas.Width *= 2;
                    }
                    if (atlas.Height == 0)
                    {
                        atlas.Height = 1;
                    }
                    else
                    {
                        atlas.Height *= 2;
                    }
                    leftovers = LayoutAtlas(textures, atlas);
                }
                Atlasses.Add(atlas);
                textures = leftovers;
            }
        }
    }

    public void SaveAtlasses(string _Destination)
    {
        int atlasCount = 0;
        string prefix = _Destination.Replace(Path.GetExtension(_Destination), "");
        string descFile = _Destination;

        StreamWriter tw = new StreamWriter(_Destination);
        tw.WriteLine("source_tex, atlas_tex, x, y, width, height");
        foreach (Atlas atlas in Atlasses)
        {
            string atlasName = $"{prefix}{atlasCount:000}.png";

            using (MagickImage img = CreateAtlasImage(atlas))
                TextureWorker.SaveImageToFile(img, atlasName);

            foreach (Node n in atlas.Nodes)
            {
                if (n.Texture != null)
                {
                    tw.Write(n.Texture.Source + ", ");
                    tw.Write(atlasName + ", ");
                    tw.Write((n.Bounds.X).ToString() + ", ");
                    tw.Write((n.Bounds.Y).ToString() + ", ");
                    tw.Write((n.Bounds.Width).ToString() + ", ");
                    tw.WriteLine((n.Bounds.Height).ToString());
                }
            }
            ++atlasCount;
        }
        tw.Close();
        tw = new StreamWriter(prefix + ".log");
        tw.WriteLine("--- LOG -------------------------------------------");
        tw.WriteLine(Log.ToString());
        tw.WriteLine("--- ERROR -----------------------------------------");
        tw.WriteLine(Error.ToString());
        tw.Close();
    }

    private void ScanForTextures(string _Path, string _Wildcard)
    {
        DirectoryInfo di = new(_Path);
        FileInfo[] files = di.GetFiles(_Wildcard, SearchOption.AllDirectories);
        foreach (FileInfo fi in files)
        {
            (int width, int height) = TextureWorker.GetImageSizeFromFile(fi.FullName);
            if (width == -1 || height == -1)
                continue;

            if (width <= AtlasSize && height <= AtlasSize)
            {
                (string texGroup, bool isMaze) = ParseFolders(_Path, fi.FullName);
                TextureInfo ti = new();

                MagickReadSettings settings = new()
                {
                    ColorSpace = ColorSpace.sRGB,
                };
                MagickImage img = new(fi.FullName);
                imagesToCleanup.Add(img);

                ti.Source = fi.FullName;
                ti.BoundingWidth = (int)img.Width;
                ti.BoundingHeight = (int)img.Height;
                
                ti.TextureGroup = texGroup;
                ti.IsMazeTexture = isMaze;

                ti.TargetX = 0;
                ti.TargetY = 0;
                
                if (!isMaze)
                {
                    img.BorderColor = MagickColors.Transparent;
                    img.BackgroundColor = MagickColors.Transparent;
                    img.Border(1);
                    IMagickGeometry? bbox = img.BoundingBox;
                    if (bbox is not null)
                    {
                        ti.TargetX = bbox.X - 1;
                        ti.TargetY = bbox.Y - 1;
                        img.Trim();
                    }
                    else
                    {
                        ti.TargetX = 0;
                        ti.TargetY = 0;
                        img.Crop(1, 1);
                    }
                    img.ResetPage();
                }
                
                ti.Width = (int)img.Width;
                ti.Height = (int)img.Height;
                ti.Image = img;

                SourceTextures.Add(ti);

                Log.WriteLine($"Added {fi.FullName}");
            }
            else
            {
                Error.WriteLine($"{fi.FullName} is too large to fix in the atlas. Skipping!");
            }
        }
    }
    
    // This script expects a certain folder structure to apply texture groups
    private static (string TextureGroup, bool IsMazeTexture) ParseFolders(string rootFolder, string filePath)
    {
        string relativeDir = Path.GetDirectoryName(Path.GetRelativePath(rootFolder, filePath));
        string texGroup = "Default";
        string[] parts = Array.Empty<string>();

        if (!string.IsNullOrEmpty(relativeDir) && relativeDir != ".")
        {
            parts = relativeDir.Split(new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length > 0)
            {
                texGroup = parts[0];
            }
        }
        
        // Filename triggers
        string fileName = Path.GetFileNameWithoutExtension(filePath);
        bool matchesMazeName = fileName.Contains("TitleTex", StringComparison.OrdinalIgnoreCase) ||
                               fileName.Contains("MazeDecor", StringComparison.OrdinalIgnoreCase) ||
                               fileName.Contains("MazeTex", StringComparison.OrdinalIgnoreCase);

        bool isMaze = matchesMazeName ||
                      texGroup.Equals("BuildingTextures", StringComparison.OrdinalIgnoreCase) ||
                      (texGroup.Equals("Default", StringComparison.OrdinalIgnoreCase) &&
                       parts.Length > 1 &&
                       parts[1].Equals("MazeTextures", StringComparison.OrdinalIgnoreCase));

        return (texGroup, isMaze);
    }

    private void HorizontalSplit(Node _ToSplit, int _Width, int _Height, List<Node> _List)
    {
        Node n1 = new Node();
        n1.Bounds.X = _ToSplit.Bounds.X + _Width + Padding;
        n1.Bounds.Y = _ToSplit.Bounds.Y;
        n1.Bounds.Width = _ToSplit.Bounds.Width - _Width - Padding;
        n1.Bounds.Height = _Height;
        n1.SplitType = SplitType.Vertical;
        Node n2 = new Node();
        n2.Bounds.X = _ToSplit.Bounds.X;
        n2.Bounds.Y = _ToSplit.Bounds.Y + _Height + Padding;
        n2.Bounds.Width = _ToSplit.Bounds.Width;
        n2.Bounds.Height = _ToSplit.Bounds.Height - _Height - Padding;
        n2.SplitType = SplitType.Horizontal;
        if (n1.Bounds.Width > 0 && n1.Bounds.Height > 0)
            _List.Add(n1);
        if (n2.Bounds.Width > 0 && n2.Bounds.Height > 0)
            _List.Add(n2);
    }

    private void VerticalSplit(Node _ToSplit, int _Width, int _Height, List<Node> _List)
    {
        Node n1 = new Node();
        n1.Bounds.X = _ToSplit.Bounds.X + _Width + Padding;
        n1.Bounds.Y = _ToSplit.Bounds.Y;
        n1.Bounds.Width = _ToSplit.Bounds.Width - _Width - Padding;
        n1.Bounds.Height = _ToSplit.Bounds.Height;
        n1.SplitType = SplitType.Vertical;
        Node n2 = new Node();
        n2.Bounds.X = _ToSplit.Bounds.X;
        n2.Bounds.Y = _ToSplit.Bounds.Y + _Height + Padding;
        n2.Bounds.Width = _Width;
        n2.Bounds.Height = _ToSplit.Bounds.Height - _Height - Padding;
        n2.SplitType = SplitType.Horizontal;
        if (n1.Bounds.Width > 0 && n1.Bounds.Height > 0)
            _List.Add(n1);
        if (n2.Bounds.Width > 0 && n2.Bounds.Height > 0)
            _List.Add(n2);
    }

    private TextureInfo FindBestFitForNode(Node _Node, List<TextureInfo> _Textures)
    {
        TextureInfo bestFit = null;
        float nodeArea = _Node.Bounds.Width * _Node.Bounds.Height;
        float maxCriteria = 0.0f;
        foreach (TextureInfo ti in _Textures)
        {
            switch (FitHeuristic)
            {
                case BestFitHeuristic.MaxOneAxis:
                    if (ti.Width <= _Node.Bounds.Width && ti.Height <= _Node.Bounds.Height)
                    {
                        float wRatio = (float)ti.Width / (float)_Node.Bounds.Width;
                        float hRatio = (float)ti.Height / (float)_Node.Bounds.Height;
                        float ratio = wRatio > hRatio ? wRatio : hRatio;
                        if (ratio > maxCriteria)
                        {
                            maxCriteria = ratio;
                            bestFit = ti;
                        }
                    }
                    break;
                case BestFitHeuristic.Area:
                    if (ti.Width <= _Node.Bounds.Width && ti.Height <= _Node.Bounds.Height)
                    {
                        float textureArea = ti.Width * ti.Height;
                        float coverage = textureArea / nodeArea;
                        if (coverage > maxCriteria)
                        {
                            maxCriteria = coverage;
                            bestFit = ti;
                        }
                    }
                    break;
            }
        }
        return bestFit;
    }

    private List<TextureInfo> LayoutAtlas(List<TextureInfo> _Textures, Atlas _Atlas)
    {
        List<Node> freeList = new List<Node>();
        List<TextureInfo> textures = new List<TextureInfo>();
        _Atlas.Nodes = new List<Node>();
        textures = _Textures.ToList();
        Node root = new Node();
        root.Bounds.Width = _Atlas.Width;
        root.Bounds.Height = _Atlas.Height;
        root.SplitType = SplitType.Horizontal;
        freeList.Add(root);
        while (freeList.Count > 0 && textures.Count > 0)
        {
            Node node = freeList[0];
            freeList.RemoveAt(0);
            TextureInfo bestFit = FindBestFitForNode(node, textures);
            if (bestFit != null)
            {
                if (node.SplitType == SplitType.Horizontal)
                {
                    HorizontalSplit(node, bestFit.Width, bestFit.Height, freeList);
                }
                else
                {
                    VerticalSplit(node, bestFit.Width, bestFit.Height, freeList);
                }
                node.Texture = bestFit;
                node.Bounds.Width = bestFit.Width;
                node.Bounds.Height = bestFit.Height;
                textures.Remove(bestFit);
            }
            _Atlas.Nodes.Add(node);
        }
        return textures;
    }

    private MagickImage CreateAtlasImage(Atlas _Atlas)
    {
        MagickImage img = new(MagickColors.Transparent, (uint)_Atlas.Width, (uint)_Atlas.Height);

        foreach (Node n in _Atlas.Nodes)
        {
            if (n.Texture is not null)
            {
                MagickImage sourceImg = n.Texture.Image;
                using IMagickImage<byte> resizedSourceImg = TextureWorker.ResizeImage(sourceImg, n.Bounds.Width, n.Bounds.Height);
                img.Composite(resizedSourceImg, n.Bounds.X, n.Bounds.Y, CompositeOperator.Copy);
            }
        }

        return img;
    }
}

string CheckValidity()
{
    string importFolder = Path.Combine(Environment.GetEnvironmentVariable("CMT_SCRIPT_PATH"), "assets", "Sprites");

    bool hadMessage = false;
    string currSpriteName = null;
    string[] dirFiles = Directory.GetFiles(importFolder, "*.png", SearchOption.AllDirectories);
    foreach (string file in dirFiles)
    {
        string FileNameWithExtension = Path.GetFileName(file);
        string stripped = Path.GetFileNameWithoutExtension(file);
        string spriteName = "";

        string[] dupFiles = Directory.GetFiles(importFolder, FileNameWithExtension, SearchOption.AllDirectories);
        if (dupFiles.Length > 1)
            throw new ScriptException("Duplicate file detected. There are " + dupFiles.Length + " files named: " + FileNameWithExtension);


        var spriteParts = sprFrameRegex.Match(stripped);
        if (!spriteParts.Groups[2].Success)
            continue;

        spriteName = spriteParts.Groups[1].Value;

        if (!Int32.TryParse(spriteParts.Groups[2].Value, out int frame))
            throw new ScriptException($"{spriteName} has an invalid frame index.");
        if (frame < 0)
            throw new ScriptException($"{spriteName} is using an invalid numbering scheme. The script has stopped for your own protection.");

        if (spriteName == currSpriteName)
            continue;
        
        string[][] spriteFrames = Directory.GetFiles(importFolder, $"{spriteName}_*.png", SearchOption.AllDirectories)
                                           .Select(x =>
                                           {
                                              var match = sprFrameRegex.Match(Path.GetFileNameWithoutExtension(x));
                                              if (match.Groups[2].Success)
                                                  return new string[] { match.Groups[1].Value, match.Groups[2].Value };
                                              else
                                                  return null;
                                           })
                                           .OfType<string[]>().ToArray();
        if (spriteFrames.Length == 1)
        {
            currSpriteName = null;
            continue;
        }    
        
        int[] frameIndexes = spriteFrames.Select(x =>
        {
            if (Int32.TryParse(x[1], out int frame))
                return (int?)frame;
            else
                return null;
        }).OfType<int?>().Cast<int>().OrderBy(x => x).ToArray();
        if (frameIndexes.Length == 1)
        {
            currSpriteName = null;
            continue;
        }

        currSpriteName = spriteName;
        
    }
    return importFolder;
}