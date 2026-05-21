using System;
using System.Collections.Generic;
using SuperTower.Runtime.Data;
using UnityEngine;

namespace SuperTower.Runtime.UI
{
    internal static class GameUiSpriteFactory
    {
        internal static Sprite CreateCircleSprite(Color fill, Color border)
        {
            const int size = 32;
            var texture = new Texture2D(size, size);
            var center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var distance = Vector2.Distance(new Vector2(x, y), center);
                    if (distance > 15f)
                    {
                        texture.SetPixel(x, y, Color.clear);
                    }
                    else if (distance > 12.5f)
                    {
                        texture.SetPixel(x, y, border);
                    }
                    else
                    {
                        texture.SetPixel(x, y, fill);
                    }
                }
            }

            texture.filterMode = FilterMode.Point;
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        internal static Sprite CreateStatIconSprite(bool attack)
        {
            const int size = 40;
            var texture = new Texture2D(size, size);
            var fill = attack ? new Color(0.95f, 0.32f, 0.24f, 1f) : new Color(0.30f, 0.70f, 1f, 1f);
            var border = new Color(0.08f, 0.05f, 0.03f, 1f);
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var sourceX = x * 32 / size;
                    var sourceY = y * 32 / size;
                    var draw = attack ? IsAttackIconPixel(sourceX, sourceY) : IsSpeedIconPixel(sourceX, sourceY);
                    var edge = draw && (
                        !(attack ? IsAttackIconPixel((x - 1) * 32 / size, sourceY) : IsSpeedIconPixel((x - 1) * 32 / size, sourceY)) ||
                        !(attack ? IsAttackIconPixel((x + 1) * 32 / size, sourceY) : IsSpeedIconPixel((x + 1) * 32 / size, sourceY)) ||
                        !(attack ? IsAttackIconPixel(sourceX, (y - 1) * 32 / size) : IsSpeedIconPixel(sourceX, (y - 1) * 32 / size)) ||
                        !(attack ? IsAttackIconPixel(sourceX, (y + 1) * 32 / size) : IsSpeedIconPixel(sourceX, (y + 1) * 32 / size)));
                    texture.SetPixel(x, y, draw ? edge ? border : fill : Color.clear);
                }
            }

            texture.filterMode = FilterMode.Point;
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        internal static Sprite CreateHealthIconSprite()
        {
            return CreatePixelIconSprite(delegate(int x, int y)
            {
                var left = Vector2.Distance(new Vector2(x, y), new Vector2(11f, 11f)) <= 6f;
                var right = Vector2.Distance(new Vector2(x, y), new Vector2(21f, 11f)) <= 6f;
                var lower = y >= 11 && y <= 28 && Math.Abs(x - 16) <= 15 - y / 2;
                return left || right || lower;
            }, new Color(0.90f, 0.10f, 0.10f, 1f), new Color(0.08f, 0.05f, 0.03f, 1f));
        }

        internal static Sprite CreateCriticalIconSprite()
        {
            const int sourceSize = 16;
            const int scale = 2;
            const int size = sourceSize * scale;
            var texture = new Texture2D(size, size);
            var rows = new[]
            {
                "......DD........",
                ".....DYYD.......",
                "....DYYYYD......",
                "...DYYYYYYD.....",
                "..DOYYYYYYOD....",
                ".DOOYYWWYYOOD...",
                "DOOOYWWWWYOOOD..",
                ".DOOYYWWYYOOD...",
                "..DOYYYDYYOD....",
                "...DYYDDYYD.....",
                "..DOYYDDYYOD....",
                ".DOOYYYYYYOOD...",
                "DOOOYYWWYYOOOD..",
                "..D.DYWWYD.D....",
                ".....DYYD.......",
                "......DD........",
            };
            var colors = new Dictionary<char, Color>
            {
                { 'D', new Color(0.46f, 0.02f, 0.02f, 1f) },
                { 'O', new Color(1f, 0.42f, 0.05f, 1f) },
                { 'Y', new Color(1f, 0.92f, 0.10f, 1f) },
                { 'W', new Color(1f, 1f, 0.78f, 1f) },
            };

            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    texture.SetPixel(x, y, Color.clear);
                }
            }

            for (var row = 0; row < rows.Length; row++)
            {
                for (var column = 0; column < rows[row].Length; column++)
                {
                    var key = rows[row][column];
                    if (!colors.TryGetValue(key, out var color))
                    {
                        continue;
                    }

                    for (var py = 0; py < scale; py++)
                    {
                        for (var px = 0; px < scale; px++)
                        {
                            texture.SetPixel(column * scale + px, size - 1 - (row * scale + py), color);
                        }
                    }
                }
            }

            texture.filterMode = FilterMode.Point;
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        internal static Sprite CreateSoftCircleSprite()
        {
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            var radius = (size - 1) * 0.5f;
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var distance = Vector2.Distance(new Vector2(x, y), center) / radius;
                    var alpha = distance <= 0.58f
                        ? 1f
                        : Mathf.Clamp01(1f - Mathf.SmoothStep(0.58f, 0.96f, distance));
                    texture.SetPixel(x, y, alpha <= 0f ? Color.clear : new Color(1f, 1f, 1f, alpha));
                }
            }

            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        internal static Sprite CreateQualityIconSprite(string quality)
        {
            const int width = 78;
            const int height = 34;
            var texture = new Texture2D(width, height);
            var fill = GameUiDisplayRules.QualityIconColor(quality);
            var scale = 4;
            var letterWidth = 5;
            var letterHeight = 7;
            var spacing = 1;
            var textWidth = (quality.Length * letterWidth + (quality.Length - 1) * spacing) * scale;
            var textHeight = letterHeight * scale;
            var startX = (width - textWidth) / 2;
            var startY = (height - textHeight) / 2;

            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    texture.SetPixel(x, y, Color.clear);
                }
            }

            for (var i = 0; i < quality.Length; i++)
            {
                DrawPixelLetter(texture, quality[i], startX + i * (letterWidth + spacing) * scale, startY, scale, fill);
            }

            texture.filterMode = FilterMode.Point;
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
        }

        internal static Sprite CreateElementIconSprite(string element)
        {
            var fill = GameUiDisplayRules.ElementIconColor(element);
            var border = new Color(0.08f, 0.05f, 0.03f, 1f);
            return CreatePixelIconSprite(delegate(int x, int y)
            {
                if (element == "Fire")
                {
                    var outer = y >= 5 && y <= 27 && Math.Abs(x - 16) <= 8 - Math.Abs(y - 18) / 3;
                    var tip = y >= 4 && y <= 14 && x >= 13 && x <= 20 && x + y <= 31;
                    var leftCut = y >= 6 && y <= 15 && x <= 15 && x + y <= 22;
                    var innerCut = y >= 15 && y <= 22 && x >= 15 && x <= 20 && x + y >= 35;
                    return (outer || tip) && !leftCut && !innerCut;
                }

                if (element == "Wind")
                {
                    var leaf = Math.Pow((x - 15) / 8f, 2f) + Math.Pow((y - 17) / 10f, 2f) <= 1f && x + y >= 21 && x + y <= 42;
                    var point = x >= 20 && x <= 25 && y >= 21 && y <= 26 && x + y >= 43;
                    var stem = Math.Abs(x - y + 4) <= 1 && x >= 8 && x <= 17 && y >= 14 && y <= 24;
                    return leaf || point || stem;
                }

                if (element == "Light")
                {
                    var center = new Vector2(15.5f, 15.5f);
                    var distance = Vector2.Distance(new Vector2(x, y), center);
                    var core = distance <= 6.5f;
                    var ray = (Math.Abs(x - 16) <= 1 || Math.Abs(y - 16) <= 1 || Math.Abs(x - y) <= 1 || Math.Abs(x + y - 31) <= 1) && distance >= 9f && distance <= 13f;
                    return core || ray;
                }

                if (element == "Dark")
                {
                    var outer = Vector2.Distance(new Vector2(x, y), new Vector2(14f, 16f)) <= 11f;
                    var inner = Vector2.Distance(new Vector2(x, y), new Vector2(20f, 13f)) <= 9.5f;
                    return outer && !inner;
                }

                var dropletTop = y >= 5 && y <= 16 && Math.Abs(x - 16) <= (y - 4) / 2;
                var dropletBody = Vector2.Distance(new Vector2(x, y), new Vector2(16f, 20f)) <= 8f && y >= 13 && y <= 28;
                return dropletTop || dropletBody;
            }, fill, border);
        }

        internal static Sprite CreateProfessionIconSprite(string profession)
        {
            var fill = GameUiDisplayRules.ProfessionIconColor(profession);
            var border = new Color(0.08f, 0.05f, 0.03f, 1f);
            return CreatePixelIconSprite(delegate(int x, int y)
            {
                if (profession == "AllRound")
                {
                    var center = new Vector2(15.5f, 15.5f);
                    var distance = Vector2.Distance(new Vector2(x, y), center);
                    var ring = distance >= 10f && distance <= 14f;
                    var shield = y >= 10 && y <= 24 && x >= 8 && x <= 15 && Math.Abs(x - 12) <= 5 - Math.Max(0, y - 15) / 3;
                    var blade = x >= 19 && x <= 25 && y >= 8 && y <= 24 && Math.Abs(x - 22) + Math.Abs(y - 13) <= 8;
                    var cross = (x >= 14 && x <= 18 && y >= 17 && y <= 26) || (y >= 20 && y <= 23 && x >= 11 && x <= 21);
                    return ring || shield || blade || cross;
                }

                if (profession == "Defense")
                {
                    var shield = y >= 4 && y <= 28 && x >= 7 && x <= 25 && Math.Abs(x - 16) <= 11 - Math.Max(0, y - 12) / 2;
                    var top = y >= 4 && y <= 10 && x >= 7 && x <= 25;
                    return shield || top;
                }

                if (profession == "Support")
                {
                    var vertical = x >= 13 && x <= 18 && y >= 6 && y <= 26;
                    var horizontal = y >= 13 && y <= 18 && x >= 6 && x <= 26;
                    var sparkle = Math.Abs(x - 24) + Math.Abs(y - 8) <= 4;
                    return vertical || horizontal || sparkle;
                }

                return IsAttackIconPixel(x, y) || IsAttackIconPixel(31 - x, y);
            }, fill, border);
        }

        internal static Sprite CreateSkillIconSprite(SkillRecord skill, bool innate)
        {
            var assetSprite = LoadSkillIconSprite(skill);
            if (assetSprite != null)
            {
                return assetSprite;
            }

            const int size = 48;
            var texture = new Texture2D(size, size);
            var palette = ResolveSkillIconPalette(skill, innate);
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var distance = Vector2.Distance(new Vector2(x, y), new Vector2(23.5f, 23.5f));
                    if (distance > 22.5f)
                    {
                        texture.SetPixel(x, y, Color.clear);
                    }
                    else if (distance > 19.5f)
                    {
                        texture.SetPixel(x, y, palette.Border);
                    }
                    else
                    {
                        var shade = ((x / 4 + y / 4) % 2 == 0) ? 0.02f : -0.02f;
                        texture.SetPixel(x, y, ShiftColor(palette.Back, shade));
                    }
                }
            }

            DrawSkillSymbol(texture, skill, palette);
            DrawSkillTierPips(texture, skill, palette);
            texture.filterMode = FilterMode.Point;
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite LoadSkillIconSprite(SkillRecord skill)
        {
            if (skill == null || string.IsNullOrWhiteSpace(skill.Id))
            {
                return null;
            }

            var texture = Resources.Load<Texture2D>("UI/SkillIcons/" + skill.Id);
            if (texture == null)
            {
                return null;
            }

            texture.filterMode = FilterMode.Point;
            return Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
        }

        internal static string ResolveRuntimeSkillIconKey(SkillRecord skill, bool innate)
        {
            if (skill == null || string.IsNullOrWhiteSpace(skill.Id))
            {
                return "skill";
            }

            return "skill_runtime_" + skill.Id + (innate ? "_innate" : "");
        }

        internal static Sprite CreateInscriptionIconSprite(InscriptionBookRecord book)
        {
            const int size = 48;
            var texture = new Texture2D(size, size);
            var back = book.InscriptionType == "Attack"
                ? new Color(0.42f, 0.12f, 0.10f, 1f)
                : book.InscriptionType == "Defense"
                    ? new Color(0.10f, 0.24f, 0.38f, 1f)
                    : new Color(0.18f, 0.32f, 0.18f, 1f);
            var main = book.QualityId == "UR"
                ? new Color(1f, 0.72f, 0.24f, 1f)
                : book.QualityId == "SSR"
                    ? new Color(0.78f, 0.48f, 1f, 1f)
                    : book.QualityId == "SR"
                        ? new Color(0.35f, 0.72f, 1f, 1f)
                        : new Color(0.45f, 0.86f, 0.52f, 1f);

            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var distance = Vector2.Distance(new Vector2(x, y), new Vector2(23.5f, 23.5f));
                    if (distance > 22.5f)
                    {
                        texture.SetPixel(x, y, Color.clear);
                    }
                    else if (distance > 19.5f)
                    {
                        texture.SetPixel(x, y, main);
                    }
                    else
                    {
                        texture.SetPixel(x, y, back);
                    }
                }
            }

            for (var y = 11; y <= 36; y++)
            {
                for (var x = 11; x <= 36; x++)
                {
                    var diamond = Math.Abs(x - 23) + Math.Abs(y - 23) <= 15;
                    var hollow = Math.Abs(x - 23) + Math.Abs(y - 23) <= 8;
                    if (diamond && !hollow)
                    {
                        texture.SetPixel(x, y, main);
                    }
                }
            }

            var pips = book.QualityId == "UR" ? 4 : book.QualityId == "SSR" ? 3 : book.QualityId == "SR" ? 2 : 1;
            for (var i = 0; i < pips; i++)
            {
                var cx = 18 + i * 6;
                for (var y = 36; y <= 39; y++)
                {
                    for (var x = cx - 1; x <= cx + 1; x++)
                    {
                        texture.SetPixel(x, y, Color.white);
                    }
                }
            }

            texture.filterMode = FilterMode.Point;
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        internal static Sprite CreatePixelIconSprite(Func<int, int, bool> isFilled, Color fill, Color border)
        {
            const int size = 40;
            var texture = new Texture2D(size, size);
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var sourceX = x * 32 / size;
                    var sourceY = y * 32 / size;
                    var draw = isFilled(sourceX, sourceY);
                    var edge = draw && (
                        !isFilled((x - 1) * 32 / size, sourceY) ||
                        !isFilled((x + 1) * 32 / size, sourceY) ||
                        !isFilled(sourceX, (y - 1) * 32 / size) ||
                        !isFilled(sourceX, (y + 1) * 32 / size));
                    texture.SetPixel(x, y, draw ? edge ? border : fill : Color.clear);
                }
            }

            texture.filterMode = FilterMode.Point;
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        internal static Sprite CreateDownArrowSprite(Color fill, Color border, Color shine)
        {
            const int size = 40;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);

            bool IsArrowPixel(int x, int y)
            {
                var stem = x >= 16 && x <= 23 && y >= 17 && y <= 34;
                var head = y >= 4 && y <= 21 && Math.Abs(x - 19.5f) <= 1.5f + (y - 4) * 0.75f;
                return stem || head;
            }

            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var draw = IsArrowPixel(x, y);
                    if (!draw)
                    {
                        texture.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    var edge = !IsArrowPixel(x - 1, y)
                        || !IsArrowPixel(x + 1, y)
                        || !IsArrowPixel(x, y - 1)
                        || !IsArrowPixel(x, y + 1);
                    var highlight = !edge && x >= 18 && x <= 20 && y >= 18 && y <= 31;
                    texture.SetPixel(x, y, edge ? border : highlight ? shine : fill);
                }
            }

            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Point;
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        internal static Sprite CreateGearSprite()
        {
            const int size = 32;
            var texture = new Texture2D(size, size);
            var fill = new Color(0.95f, 0.82f, 0.45f, 1f);
            var border = new Color(0.30f, 0.20f, 0.08f, 1f);
            var center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var offset = new Vector2(x, y) - center;
                    var distance = offset.magnitude;
                    var angle = Mathf.Atan2(offset.y, offset.x);
                    var tooth = Mathf.Abs(Mathf.Sin(angle * 6f)) > 0.72f && distance >= 10f && distance <= 15f;
                    var ring = distance >= 7f && distance <= 12.5f;
                    var hole = distance < 4.5f;
                    var draw = (tooth || ring) && !hole;
                    var edge = draw && (distance < 7.8f || distance > 11.7f || distance > 14.1f);
                    texture.SetPixel(x, y, draw ? edge ? border : fill : Color.clear);
                }
            }

            texture.filterMode = FilterMode.Point;
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        internal static Sprite CreateTowerFlagSprite()
        {
            return CreatePixelIconSprite(delegate(int x, int y)
            {
                var pole = x >= 8 && x <= 10 && y >= 5 && y <= 28;
                var flag = x >= 10 && x <= 25 && y >= 6 && y <= 17 && x + y <= 39;
                var foot = y >= 27 && y <= 29 && x >= 5 && x <= 17;
                return pole || flag || foot;
            }, new Color(0.98f, 0.78f, 0.20f, 1f), new Color(0.12f, 0.07f, 0.03f, 1f));
        }

        internal static Sprite CreateTowerGateSprite()
        {
            return CreatePixelIconSprite(delegate(int x, int y)
            {
                var wall = x >= 5 && x <= 27 && y >= 8 && y <= 29;
                var arch = Math.Pow((x - 16) / 9f, 2f) + Math.Pow((y - 18) / 11f, 2f) <= 1f && y >= 11;
                var door = x >= 11 && x <= 21 && y >= 9 && y <= 22;
                var crenel = y >= 25 && y <= 29 && ((x >= 5 && x <= 9) || (x >= 14 && x <= 18) || (x >= 23 && x <= 27));
                return (wall || crenel) && !(arch && door);
            }, new Color(0.72f, 0.30f, 0.20f, 1f), new Color(0.12f, 0.07f, 0.03f, 1f));
        }

        internal static Sprite CreatePartSprite(int shape)
        {
            const int size = 32;
            var texture = new Texture2D(size, size);
            var fill = new Color(0.82f, 0.96f, 0.62f, 1f);
            var border = new Color(0.14f, 0.29f, 0.14f, 1f);
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var draw = IsPartPixel(shape, x, y);
                    var edge = draw && (
                        !IsPartPixel(shape, x - 1, y) ||
                        !IsPartPixel(shape, x + 1, y) ||
                        !IsPartPixel(shape, x, y - 1) ||
                        !IsPartPixel(shape, x, y + 1));
                    texture.SetPixel(x, y, draw ? edge ? border : fill : Color.clear);
                }
            }

            texture.filterMode = FilterMode.Point;
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        internal static Sprite CreateRoleLevelBadgeSprite(string element, string profession)
        {
            const int size = 96;
            var texture = new Texture2D(size, size);
            var fill = GameUiDisplayRules.ElementIconColor(element);
            var border = new Color(0.025f, 0.018f, 0.012f, 1f);
            var innerBorder = new Color(1f, 0.86f, 0.34f, 1f);
            var highlight = new Color(1f, 0.96f, 0.68f, 1f);

            bool IsFilled(int x, int y)
            {
                var nx = (x + 0.5f - size * 0.5f) / (size * 0.5f);
                var ny = (y + 0.5f - size * 0.5f) / (size * 0.5f);
                if (profession == "AllRound")
                {
                    var distance = Mathf.Sqrt(nx * nx + ny * ny);
                    return distance <= 0.94f && distance >= 0.08f;
                }

                if (profession == "Defense")
                {
                    if (ny < -0.88f || ny > 0.82f)
                    {
                        return false;
                    }

                    var width = ny < -0.22f
                        ? Mathf.Lerp(0.18f, 0.74f, Mathf.Clamp01((ny + 0.88f) / 0.66f))
                        : 0.74f;
                    return Math.Abs(nx) <= width;
                }

                if (profession == "Support")
                {
                    var vertical = Math.Abs(nx) <= 0.42f && Math.Abs(ny) <= 0.88f;
                    var horizontal = Math.Abs(nx) <= 0.84f && Math.Abs(ny) <= 0.42f;
                    return vertical || horizontal;
                }

                return Math.Abs(nx) * 0.86f + Math.Abs(ny) <= 0.98f;
            }

            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var inside = IsFilled(x, y);
                    if (!inside)
                    {
                        texture.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    var edge = !IsFilled(Mathf.Clamp(x - 3, 0, size - 1), y)
                        || !IsFilled(Mathf.Clamp(x + 3, 0, size - 1), y)
                        || !IsFilled(x, Mathf.Clamp(y - 3, 0, size - 1))
                        || !IsFilled(x, Mathf.Clamp(y + 3, 0, size - 1));
                    var innerEdge = !edge && (!IsFilled(Mathf.Clamp(x - 7, 0, size - 1), y)
                        || !IsFilled(Mathf.Clamp(x + 7, 0, size - 1), y)
                        || !IsFilled(x, Mathf.Clamp(y - 7, 0, size - 1))
                        || !IsFilled(x, Mathf.Clamp(y + 7, 0, size - 1)));
                    var shine = y > size * 0.54f && x < size * 0.54f;
                    texture.SetPixel(x, y, edge ? border : innerEdge ? innerBorder : shine ? Color.Lerp(fill, highlight, 0.18f) : fill);
                }
            }

            texture.filterMode = FilterMode.Point;
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        internal static Sprite CreateRoundedRectSprite(int size, int radius)
        {
            var texture = new Texture2D(size, size);
            var innerMax = size - 1 - radius;
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var cx = x < radius ? radius : x > innerMax ? innerMax : x;
                    var cy = y < radius ? radius : y > innerMax ? innerMax : y;
                    var distance = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy));
                    texture.SetPixel(x, y, distance <= radius ? Color.white : Color.clear);
                }
            }

            texture.filterMode = FilterMode.Point;
            texture.Apply();
            return Sprite.Create(
                texture,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(radius, radius, radius, radius));
        }

        internal static Sprite CreateRoundedRectBorderSprite(int size, int radius, int thickness)
        {
            var texture = new Texture2D(size, size);
            var innerSize = size - thickness * 2;
            var innerRadius = Math.Max(0, radius - thickness);
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var outer = IsInsideRoundedRect(x, y, size, radius);
                    var inner = x >= thickness
                        && y >= thickness
                        && x < size - thickness
                        && y < size - thickness
                        && IsInsideRoundedRect(x - thickness, y - thickness, innerSize, innerRadius);
                    texture.SetPixel(x, y, outer && !inner ? Color.white : Color.clear);
                }
            }

            texture.filterMode = FilterMode.Point;
            texture.Apply();
            return Sprite.Create(
                texture,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(radius, radius, radius, radius));
        }

        internal static Sprite CreateCircleBorderSprite(int size, int thickness)
        {
            var texture = new Texture2D(size, size);
            var center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            var outerRadius = size * 0.5f - 1f;
            var innerRadius = Mathf.Max(0f, outerRadius - thickness);
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var distance = Vector2.Distance(new Vector2(x, y), center);
                    texture.SetPixel(x, y, distance <= outerRadius && distance >= innerRadius ? Color.white : Color.clear);
                }
            }

            texture.filterMode = FilterMode.Point;
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        internal static Sprite CreateCrossSprite(int size, int thickness)
        {
            var texture = new Texture2D(size, size);
            var center = size / 2;
            var halfThickness = Mathf.Max(1, thickness / 2);
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var horizontal = Math.Abs(y - center) <= halfThickness && x >= 4 && x < size - 4;
                    var vertical = Math.Abs(x - center) <= halfThickness && y >= 4 && y < size - 4;
                    texture.SetPixel(x, y, horizontal || vertical ? Color.white : Color.clear);
                }
            }

            texture.filterMode = FilterMode.Point;
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        internal static Sprite CreateDiamondSprite(int size)
        {
            var texture = new Texture2D(size, size);
            var center = (size - 1) * 0.5f;
            var radius = size * 0.42f;
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var distance = Math.Abs(x - center) + Math.Abs(y - center);
                    texture.SetPixel(x, y, distance <= radius ? Color.white : Color.clear);
                }
            }

            texture.filterMode = FilterMode.Point;
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        internal static Sprite CreateXSprite(int size, int thickness)
        {
            var texture = new Texture2D(size, size);
            var halfThickness = Mathf.Max(1, thickness / 2);
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var main = Math.Abs(x - y) <= halfThickness;
                    var cross = Math.Abs(x + y - (size - 1)) <= halfThickness;
                    var inside = x >= 5 && y >= 5 && x < size - 5 && y < size - 5;
                    texture.SetPixel(x, y, inside && (main || cross) ? Color.white : Color.clear);
                }
            }

            texture.filterMode = FilterMode.Point;
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        internal static Sprite CreateHeartSprite(int size)
        {
            var texture = new Texture2D(size, size);
            var center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.56f);
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var nx = (x - center.x) / (size * 0.45f);
                    var ny = (center.y - y) / (size * 0.45f);
                    var a = nx * nx + ny * ny - 0.3f;
                    var heart = a * a * a - nx * nx * ny * ny * ny <= 0f;
                    texture.SetPixel(x, y, heart ? Color.white : Color.clear);
                }
            }

            texture.filterMode = FilterMode.Point;
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private struct SkillIconPalette
        {
            public Color Back;
            public Color Main;
            public Color Accent;
            public Color Border;
        }

        private static SkillIconPalette ResolveSkillIconPalette(SkillRecord skill, bool innate)
        {
            if (innate || IsExclusiveSkill(skill))
            {
                return new SkillIconPalette
                {
                    Back = new Color(0.34f, 0.10f, 0.52f, 1f),
                    Main = new Color(0.95f, 0.62f, 1f, 1f),
                    Accent = new Color(0.64f, 0.30f, 1f, 1f),
                    Border = new Color(0.16f, 0.04f, 0.25f, 1f),
                };
            }

            if (skill.AcquireType == "BossOnly" || skill.Id.Contains("_boss_"))
            {
                return new SkillIconPalette
                {
                    Back = new Color(0.18f, 0.06f, 0.08f, 1f),
                    Main = new Color(1f, 0.38f, 0.24f, 1f),
                    Accent = new Color(1f, 0.78f, 0.18f, 1f),
                    Border = new Color(0.06f, 0.02f, 0.02f, 1f),
                };
            }

            if (skill.SkillTier == "Advanced")
            {
                return new SkillIconPalette
                {
                    Back = new Color(0.36f, 0.08f, 0.06f, 1f),
                    Main = new Color(1f, 0.30f, 0.18f, 1f),
                    Accent = new Color(1f, 0.74f, 0.18f, 1f),
                    Border = new Color(0.12f, 0.02f, 0.02f, 1f),
                };
            }

            return new SkillIconPalette
            {
                Back = new Color(0.08f, 0.17f, 0.36f, 1f),
                Main = new Color(0.30f, 0.64f, 1f, 1f),
                Accent = new Color(0.72f, 0.94f, 1f, 1f),
                Border = new Color(0.02f, 0.05f, 0.12f, 1f),
            };
        }

        private static bool IsExclusiveSkill(SkillRecord skill)
        {
            if (skill == null)
            {
                return false;
            }

            return EqualsIgnoreCase(skill.AcquireType, "Exclusive")
                || EqualsIgnoreCase(skill.SkillTier, "Exclusive")
                || ContainsIgnoreCase(skill.Id, "Skill")
                || ContainsIgnoreCase(skill.Id, "exclusive")
                || ContainsIgnoreCase(skill.IconId, "Skill")
                || ContainsIgnoreCase(skill.IconId, "exclusive");
        }

        private static Color ShiftColor(Color color, float amount)
        {
            return new Color(
                Mathf.Clamp01(color.r + amount),
                Mathf.Clamp01(color.g + amount),
                Mathf.Clamp01(color.b + amount),
                color.a);
        }

        private static void DrawSkillSymbol(Texture2D texture, SkillRecord skill, SkillIconPalette palette)
        {
            var id = skill.Id;
            var effectIds = skill.EffectIds ?? string.Empty;
            if (id.Contains("critical"))
            {
                FillDiamond(texture, 24, 22, 12, palette.Accent);
                FillCircle(texture, 24, 22, 5, Color.white);
            }
            else if (id.Contains("combo"))
            {
                DrawSlash(texture, 14, 33, 30, 13, 4, palette.Main);
                DrawSlash(texture, 20, 35, 36, 15, 3, palette.Accent);
            }
            else if (id.Contains("chase"))
            {
                DrawArrow(texture, 11, 30, 31, 16, palette.Main);
                DrawArrow(texture, 17, 34, 37, 20, palette.Accent);
            }
            else if (id.Contains("block") || id.Contains("guard") || id.Contains("shield") || effectIds.Contains("shield_wall"))
            {
                FillShield(texture, palette.Main, palette.Accent);
            }
            else if (id.Contains("ghost") || id.Contains("revival"))
            {
                FillGhost(texture, palette.Main, palette.Accent);
            }
            else if (id.Contains("exorcism") || id.Contains("summon_slayer"))
            {
                FillDiamond(texture, 24, 24, 14, palette.Main);
                DrawCross(texture, 24, 24, 9, 4, palette.Accent);
            }
            else if (id.Contains("flying"))
            {
                FillWing(texture, 15, palette.Main);
                FillWing(texture, 33, palette.Accent);
            }
            else if (id.Contains("lifesteal") || id.Contains("blood"))
            {
                FillDroplet(texture, palette.Main);
                FillCircle(texture, 28, 18, 4, palette.Accent);
            }
            else if (id.Contains("heal") || id.Contains("aid") || id.Contains("regen") || skill.SkillType == "Heal")
            {
                DrawCross(texture, 24, 24, 13, 6, palette.Main);
                FillCircle(texture, 33, 15, 3, palette.Accent);
            }
            else if (skill.SkillType == "Buff")
            {
                FillDiamond(texture, 24, 24, 13, palette.Main);
                DrawArrow(texture, 24, 32, 24, 14, palette.Accent);
            }
            else if (skill.SkillType == "Debuff" || effectIds.Contains("down") || effectIds.Contains("vulnerable"))
            {
                FillDiamond(texture, 24, 24, 13, palette.Main);
                DrawArrow(texture, 24, 14, 24, 32, palette.Accent);
            }
            else if (id.Contains("reflect") || id.Contains("counter"))
            {
                DrawArc(texture, 24, 24, 12, palette.Main);
                DrawArrow(texture, 13, 23, 21, 13, palette.Accent);
            }
            else if (id.Contains("element"))
            {
                FillCircle(texture, 24, 24, 13, palette.Main);
                DrawCross(texture, 24, 24, 10, 3, palette.Accent);
            }
            else
            {
                DrawSlash(texture, 13, 35, 35, 13, 5, palette.Main);
                FillDiamond(texture, 32, 15, 5, palette.Accent);
            }
        }

        private static void DrawSkillTierPips(Texture2D texture, SkillRecord skill, SkillIconPalette palette)
        {
            var count = skill.SkillTier == "Advanced" ? 2 : 1;
            if (skill.AcquireType == "Exclusive" || skill.Id.Contains("_Skill_"))
            {
                count = 3;
            }

            if (skill.AcquireType == "BossOnly")
            {
                count = 0;
            }

            for (var i = 0; i < count; i++)
            {
                FillCircle(texture, 16 + i * 8, 39, 2, palette.Accent);
            }
        }

        private static void DrawPixelLetter(Texture2D texture, char letter, int startX, int startY, int scale, Color color)
        {
            var rows = PixelLetterRows(letter);
            for (var y = 0; y < rows.Length; y++)
            {
                for (var x = 0; x < rows[y].Length; x++)
                {
                    if (rows[y][x] != '1')
                    {
                        continue;
                    }

                    for (var py = 0; py < scale; py++)
                    {
                        for (var px = 0; px < scale; px++)
                        {
                            texture.SetPixel(startX + x * scale + px, startY + (rows.Length - 1 - y) * scale + py, color);
                        }
                    }
                }
            }
        }

        private static string[] PixelLetterRows(char letter)
        {
            if (letter == 'R')
            {
                return new[] { "11110", "10001", "10001", "11110", "10100", "10010", "10001" };
            }

            if (letter == 'S')
            {
                return new[] { "01111", "10000", "10000", "01110", "00001", "00001", "11110" };
            }

            if (letter == 'U')
            {
                return new[] { "10001", "10001", "10001", "10001", "10001", "10001", "01110" };
            }

            if (letter == 'L')
            {
                return new[] { "10000", "10000", "10000", "10000", "10000", "10000", "11111" };
            }

            if (letter == 'E')
            {
                return new[] { "11111", "10000", "10000", "11110", "10000", "10000", "11111" };
            }

            return new[] { "10001", "11001", "10101", "10011", "10001", "10001", "10001" };
        }

        private static void FillCircle(Texture2D texture, int cx, int cy, int radius, Color color)
        {
            for (var y = cy - radius; y <= cy + radius; y++)
            {
                for (var x = cx - radius; x <= cx + radius; x++)
                {
                    if (x >= 0 && y >= 0 && x < texture.width && y < texture.height && Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy)) <= radius)
                    {
                        texture.SetPixel(x, y, color);
                    }
                }
            }
        }

        private static void FillDiamond(Texture2D texture, int cx, int cy, int radius, Color color)
        {
            for (var y = cy - radius; y <= cy + radius; y++)
            {
                for (var x = cx - radius; x <= cx + radius; x++)
                {
                    if (x >= 0 && y >= 0 && x < texture.width && y < texture.height && Math.Abs(x - cx) + Math.Abs(y - cy) <= radius)
                    {
                        texture.SetPixel(x, y, color);
                    }
                }
            }
        }

        private static void DrawSlash(Texture2D texture, int x0, int y0, int x1, int y1, int thickness, Color color)
        {
            var steps = Math.Max(Math.Abs(x1 - x0), Math.Abs(y1 - y0));
            for (var i = 0; i <= steps; i++)
            {
                var t = i / (float)Math.Max(1, steps);
                FillCircle(texture, Mathf.RoundToInt(Mathf.Lerp(x0, x1, t)), Mathf.RoundToInt(Mathf.Lerp(y0, y1, t)), thickness, color);
            }
        }

        private static void DrawArrow(Texture2D texture, int x0, int y0, int x1, int y1, Color color)
        {
            DrawSlash(texture, x0, y0, x1, y1, 2, color);
            var dx = Math.Sign(x1 - x0);
            var dy = Math.Sign(y1 - y0);
            DrawSlash(texture, x1, y1, x1 - dx * 7, y1, 2, color);
            DrawSlash(texture, x1, y1, x1, y1 - dy * 7, 2, color);
        }

        private static void DrawCross(Texture2D texture, int cx, int cy, int radius, int thickness, Color color)
        {
            for (var y = cy - radius; y <= cy + radius; y++)
            {
                for (var x = cx - radius; x <= cx + radius; x++)
                {
                    var draw = Math.Abs(x - cx) <= thickness / 2 && Math.Abs(y - cy) <= radius
                        || Math.Abs(y - cy) <= thickness / 2 && Math.Abs(x - cx) <= radius;
                    if (draw && x >= 0 && y >= 0 && x < texture.width && y < texture.height)
                    {
                        texture.SetPixel(x, y, color);
                    }
                }
            }
        }

        private static void FillShield(Texture2D texture, Color main, Color accent)
        {
            for (var y = 11; y <= 36; y++)
            {
                for (var x = 13; x <= 35; x++)
                {
                    var width = 12 - Math.Max(0, y - 18) / 2;
                    if (Math.Abs(x - 24) <= width)
                    {
                        texture.SetPixel(x, y, main);
                    }
                }
            }

            DrawSlash(texture, 24, 14, 24, 32, 2, accent);
        }

        private static void FillGhost(Texture2D texture, Color main, Color accent)
        {
            FillCircle(texture, 24, 19, 10, main);
            for (var y = 19; y <= 35; y++)
            {
                for (var x = 15; x <= 33; x++)
                {
                    if (Math.Abs(x - 24) <= 10)
                    {
                        texture.SetPixel(x, y, main);
                    }
                }
            }

            FillCircle(texture, 20, 18, 2, accent);
            FillCircle(texture, 28, 18, 2, accent);
        }

        private static void FillWing(Texture2D texture, int cx, Color color)
        {
            for (var y = 14; y <= 32; y++)
            {
                for (var x = cx - 11; x <= cx + 11; x++)
                {
                    if (x >= 0 && x < texture.width && Math.Abs(x - cx) + Math.Abs(y - 23) <= 13 && ((x < 24) == (cx < 24)))
                    {
                        texture.SetPixel(x, y, color);
                    }
                }
            }
        }

        private static void FillDroplet(Texture2D texture, Color color)
        {
            for (var y = 10; y <= 35; y++)
            {
                for (var x = 14; x <= 32; x++)
                {
                    var top = y <= 20 && Math.Abs(x - 23) <= (y - 8) / 2;
                    var body = Vector2.Distance(new Vector2(x, y), new Vector2(23f, 25f)) <= 10f;
                    if (top || body)
                    {
                        texture.SetPixel(x, y, color);
                    }
                }
            }
        }

        private static void DrawArc(Texture2D texture, int cx, int cy, int radius, Color color)
        {
            for (var degree = 30; degree <= 300; degree += 6)
            {
                var angle = degree * Mathf.Deg2Rad;
                var x = cx + Mathf.RoundToInt(Mathf.Cos(angle) * radius);
                var y = cy + Mathf.RoundToInt(Mathf.Sin(angle) * radius);
                FillCircle(texture, x, y, 2, color);
            }
        }

        private static bool IsAttackIconPixel(int x, int y)
        {
            if (x < 0 || x >= 32 || y < 0 || y >= 32)
            {
                return false;
            }

            var blade = Math.Abs((x + y) - 29) <= 2 && x >= 10 && x <= 27 && y >= 3 && y <= 20;
            var tip = x >= 24 && x <= 29 && y >= 1 && y <= 7 && x + y <= 32;
            var guard = x >= 7 && x <= 18 && y >= 17 && y <= 21 && Math.Abs((x - y) + 11) <= 5;
            var handle = Math.Abs((x + y) - 29) <= 2 && x >= 3 && x <= 11 && y >= 20 && y <= 28;
            var pommel = x >= 2 && x <= 7 && y >= 25 && y <= 30;
            return blade || tip || guard || handle || pommel;
        }

        private static bool IsSpeedIconPixel(int x, int y)
        {
            if (x < 0 || x >= 32 || y < 0 || y >= 32)
            {
                return false;
            }

            var boltTop = x >= 14 && x <= 25 && y >= 2 && y <= 15 && x + y <= 31;
            var boltMid = x >= 8 && x <= 20 && y >= 12 && y <= 19 && x + y >= 24 && x + y <= 35;
            var boltLow = x >= 6 && x <= 17 && y >= 17 && y <= 30 && x + y >= 28 && x + y <= 40;
            var cut = x >= 15 && x <= 23 && y >= 17 && y <= 25 && x + y >= 39;
            return (boltTop || boltMid || boltLow) && !cut;
        }

        private static bool IsPartPixel(int shape, int x, int y)
        {
            if (x < 0 || x >= 32 || y < 0 || y >= 32)
            {
                return false;
            }

            var cx = x - 16;
            var cy = y - 16;
            switch (shape)
            {
                case 0:
                    return Math.Abs(cx + cy) <= 2 && x > 8 && x < 27 && y > 5 && y < 25;
                case 1:
                    return y >= 8 && y <= 22 && x >= 7 && x <= 25 && (y < 14 || x < 11 || x > 21);
                case 2:
                    return y >= 7 && y <= 25 && x >= 8 && x <= 24 && !(y < 13 && x > 12 && x < 20);
                case 3:
                    return y >= 6 && y <= 26 && ((x >= 9 && x <= 14) || (x >= 18 && x <= 23));
                case 4:
                    return (y >= 18 && y <= 24 && x >= 7 && x <= 25) || (y >= 10 && y < 18 && x >= 15 && x <= 23);
                case 5:
                    return y >= 13 && y <= 19 && x >= 5 && x <= 27 || (x >= 13 && x <= 19 && y >= 10 && y <= 22);
                case 6:
                    return Math.Abs(cx) + Math.Abs(cy) <= 11 && Math.Abs(cx) + Math.Abs(cy) >= 7;
                case 7:
                    return cx * cx + cy * cy <= 100 && cx * cx + cy * cy >= 42;
                case 8:
                    return x >= 8 && x <= 24 && y >= 9 && y <= 23 && !(x > 12 && x < 20 && y > 12 && y < 20);
                case 9:
                    return y >= 5 && y <= 27 && x >= 9 + y / 7 && x <= 23 - y / 9;
                case 10:
                    return x >= 9 && x <= 23 && y >= 6 && y <= 26 && Math.Abs(cx) + Math.Abs(cy) <= 13;
                case 11:
                    return (Math.Abs(cx) + Math.Abs(cy) <= 9 && y >= 9 && y <= 24)
                        || (x >= 15 && x <= 17 && y >= 5 && y <= 10);
                default:
                    return x >= 9 && x <= 23 && y >= 9 && y <= 23;
            }
        }

        private static bool IsInsideRoundedRect(int x, int y, int size, int radius)
        {
            var innerMax = size - 1 - radius;
            var cx = x < radius ? radius : x > innerMax ? innerMax : x;
            var cy = y < radius ? radius : y > innerMax ? innerMax : y;
            return Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy)) <= radius;
        }

        private static bool EqualsIgnoreCase(string left, string right)
        {
            return string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
        }

        private static bool ContainsIgnoreCase(string value, string pattern)
        {
            return !string.IsNullOrWhiteSpace(value)
                && value.IndexOf(pattern, StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}
