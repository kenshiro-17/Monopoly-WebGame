// Monopoly Game - Board Data
// Complete board layout with all 40 spaces

using System.Collections.Generic;
using UnityEngine;

namespace Monopoly.Shared
{
    [System.Serializable]
    public class BoardSpace
    {
        public int Id;
        public string Name;
        public SpaceType Type;
        public ColorGroup Group;
        public int Price;
        public int[] Rent;
        public int HouseCost;
        public int TaxAmount;
    }
    
    [System.Serializable]
    public class PlayerToken
    {
        public int Id;
        public string Name;
        public Color Color;
    }
    
    public static class BoardData
    {
        public static readonly int[] RailroadRent = { 25, 50, 100, 200 };
        public static readonly int[] UtilityMultiplier = { 4, 10 };
        
        public static readonly Dictionary<ColorGroup, int> MonopolyRequirements = new Dictionary<ColorGroup, int>
        {
            { ColorGroup.Brown, 2 },
            { ColorGroup.LightBlue, 3 },
            { ColorGroup.Pink, 3 },
            { ColorGroup.Orange, 3 },
            { ColorGroup.Red, 3 },
            { ColorGroup.Yellow, 3 },
            { ColorGroup.Green, 3 },
            { ColorGroup.DarkBlue, 2 },
            { ColorGroup.Railroad, 4 },
            { ColorGroup.Utility, 2 }
        };
        
        public static readonly Dictionary<ColorGroup, Color> GroupColors = new Dictionary<ColorGroup, Color>
        {
            { ColorGroup.Brown, new Color(0.545f, 0.271f, 0.075f) },
            { ColorGroup.LightBlue, new Color(0.678f, 0.847f, 0.902f) },
            { ColorGroup.Pink, new Color(0.855f, 0.439f, 0.839f) },
            { ColorGroup.Orange, new Color(1.0f, 0.647f, 0.0f) },
            { ColorGroup.Red, new Color(0.863f, 0.078f, 0.235f) },
            { ColorGroup.Yellow, new Color(1.0f, 0.984f, 0.0f) },
            { ColorGroup.Green, new Color(0.0f, 0.502f, 0.0f) },
            { ColorGroup.DarkBlue, new Color(0.0f, 0.0f, 0.545f) },
            { ColorGroup.Railroad, new Color(0.2f, 0.2f, 0.2f) },
            { ColorGroup.Utility, new Color(0.5f, 0.5f, 0.5f) }
        };
        
        public static readonly PlayerToken[] PlayerTokens = new PlayerToken[]
        {
            new PlayerToken { Id = 0, Name = "Car", Color = new Color(0.906f, 0.298f, 0.235f) },
            new PlayerToken { Id = 1, Name = "Dog", Color = new Color(0.204f, 0.596f, 0.859f) },
            new PlayerToken { Id = 2, Name = "Hat", Color = new Color(0.180f, 0.800f, 0.443f) },
            new PlayerToken { Id = 3, Name = "Ship", Color = new Color(0.608f, 0.349f, 0.714f) },
            new PlayerToken { Id = 4, Name = "Thimble", Color = new Color(0.953f, 0.612f, 0.071f) },
            new PlayerToken { Id = 5, Name = "Boot", Color = new Color(0.102f, 0.737f, 0.612f) },
            new PlayerToken { Id = 6, Name = "Wheelbarrow", Color = new Color(0.914f, 0.118f, 0.388f) },
            new PlayerToken { Id = 7, Name = "Cat", Color = new Color(0.376f, 0.490f, 0.545f) }
        };
        
        public static readonly BoardSpace[] Spaces = new BoardSpace[]
        {
            // Bottom row (0-9)
            new BoardSpace { Id = 0, Name = "GO", Type = SpaceType.Go },
            new BoardSpace { Id = 1, Name = "Mediterranean Avenue", Type = SpaceType.Property, Group = ColorGroup.Brown, Price = 60, Rent = new[] { 2, 10, 30, 90, 160, 250 }, HouseCost = 50 },
            new BoardSpace { Id = 2, Name = "Community Chest", Type = SpaceType.CommunityChest },
            new BoardSpace { Id = 3, Name = "Baltic Avenue", Type = SpaceType.Property, Group = ColorGroup.Brown, Price = 60, Rent = new[] { 4, 20, 60, 180, 320, 450 }, HouseCost = 50 },
            new BoardSpace { Id = 4, Name = "Income Tax", Type = SpaceType.Tax, TaxAmount = 200 },
            new BoardSpace { Id = 5, Name = "Reading Railroad", Type = SpaceType.Railroad, Group = ColorGroup.Railroad, Price = 200 },
            new BoardSpace { Id = 6, Name = "Oriental Avenue", Type = SpaceType.Property, Group = ColorGroup.LightBlue, Price = 100, Rent = new[] { 6, 30, 90, 270, 400, 550 }, HouseCost = 50 },
            new BoardSpace { Id = 7, Name = "Chance", Type = SpaceType.Chance },
            new BoardSpace { Id = 8, Name = "Vermont Avenue", Type = SpaceType.Property, Group = ColorGroup.LightBlue, Price = 100, Rent = new[] { 6, 30, 90, 270, 400, 550 }, HouseCost = 50 },
            new BoardSpace { Id = 9, Name = "Connecticut Avenue", Type = SpaceType.Property, Group = ColorGroup.LightBlue, Price = 120, Rent = new[] { 8, 40, 100, 300, 450, 600 }, HouseCost = 50 },
            
            // Left side (10-19)
            new BoardSpace { Id = 10, Name = "Jail / Just Visiting", Type = SpaceType.Jail },
            new BoardSpace { Id = 11, Name = "St. Charles Place", Type = SpaceType.Property, Group = ColorGroup.Pink, Price = 140, Rent = new[] { 10, 50, 150, 450, 625, 750 }, HouseCost = 100 },
            new BoardSpace { Id = 12, Name = "Electric Company", Type = SpaceType.Utility, Group = ColorGroup.Utility, Price = 150 },
            new BoardSpace { Id = 13, Name = "States Avenue", Type = SpaceType.Property, Group = ColorGroup.Pink, Price = 140, Rent = new[] { 10, 50, 150, 450, 625, 750 }, HouseCost = 100 },
            new BoardSpace { Id = 14, Name = "Virginia Avenue", Type = SpaceType.Property, Group = ColorGroup.Pink, Price = 160, Rent = new[] { 12, 60, 180, 500, 700, 900 }, HouseCost = 100 },
            new BoardSpace { Id = 15, Name = "Pennsylvania Railroad", Type = SpaceType.Railroad, Group = ColorGroup.Railroad, Price = 200 },
            new BoardSpace { Id = 16, Name = "St. James Place", Type = SpaceType.Property, Group = ColorGroup.Orange, Price = 180, Rent = new[] { 14, 70, 200, 550, 750, 950 }, HouseCost = 100 },
            new BoardSpace { Id = 17, Name = "Community Chest", Type = SpaceType.CommunityChest },
            new BoardSpace { Id = 18, Name = "Tennessee Avenue", Type = SpaceType.Property, Group = ColorGroup.Orange, Price = 180, Rent = new[] { 14, 70, 200, 550, 750, 950 }, HouseCost = 100 },
            new BoardSpace { Id = 19, Name = "New York Avenue", Type = SpaceType.Property, Group = ColorGroup.Orange, Price = 200, Rent = new[] { 16, 80, 220, 600, 800, 1000 }, HouseCost = 100 },
            
            // Top row (20-29)
            new BoardSpace { Id = 20, Name = "Free Parking", Type = SpaceType.FreeParking },
            new BoardSpace { Id = 21, Name = "Kentucky Avenue", Type = SpaceType.Property, Group = ColorGroup.Red, Price = 220, Rent = new[] { 18, 90, 250, 700, 875, 1050 }, HouseCost = 150 },
            new BoardSpace { Id = 22, Name = "Chance", Type = SpaceType.Chance },
            new BoardSpace { Id = 23, Name = "Indiana Avenue", Type = SpaceType.Property, Group = ColorGroup.Red, Price = 220, Rent = new[] { 18, 90, 250, 700, 875, 1050 }, HouseCost = 150 },
            new BoardSpace { Id = 24, Name = "Illinois Avenue", Type = SpaceType.Property, Group = ColorGroup.Red, Price = 240, Rent = new[] { 20, 100, 300, 750, 925, 1100 }, HouseCost = 150 },
            new BoardSpace { Id = 25, Name = "B&O Railroad", Type = SpaceType.Railroad, Group = ColorGroup.Railroad, Price = 200 },
            new BoardSpace { Id = 26, Name = "Atlantic Avenue", Type = SpaceType.Property, Group = ColorGroup.Yellow, Price = 260, Rent = new[] { 22, 110, 330, 800, 975, 1150 }, HouseCost = 150 },
            new BoardSpace { Id = 27, Name = "Ventnor Avenue", Type = SpaceType.Property, Group = ColorGroup.Yellow, Price = 260, Rent = new[] { 22, 110, 330, 800, 975, 1150 }, HouseCost = 150 },
            new BoardSpace { Id = 28, Name = "Water Works", Type = SpaceType.Utility, Group = ColorGroup.Utility, Price = 150 },
            new BoardSpace { Id = 29, Name = "Marvin Gardens", Type = SpaceType.Property, Group = ColorGroup.Yellow, Price = 280, Rent = new[] { 24, 120, 360, 850, 1025, 1200 }, HouseCost = 150 },
            
            // Right side (30-39)
            new BoardSpace { Id = 30, Name = "Go To Jail", Type = SpaceType.GoToJail },
            new BoardSpace { Id = 31, Name = "Pacific Avenue", Type = SpaceType.Property, Group = ColorGroup.Green, Price = 300, Rent = new[] { 26, 130, 390, 900, 1100, 1275 }, HouseCost = 200 },
            new BoardSpace { Id = 32, Name = "North Carolina Avenue", Type = SpaceType.Property, Group = ColorGroup.Green, Price = 300, Rent = new[] { 26, 130, 390, 900, 1100, 1275 }, HouseCost = 200 },
            new BoardSpace { Id = 33, Name = "Community Chest", Type = SpaceType.CommunityChest },
            new BoardSpace { Id = 34, Name = "Pennsylvania Avenue", Type = SpaceType.Property, Group = ColorGroup.Green, Price = 320, Rent = new[] { 28, 150, 450, 1000, 1200, 1400 }, HouseCost = 200 },
            new BoardSpace { Id = 35, Name = "Short Line Railroad", Type = SpaceType.Railroad, Group = ColorGroup.Railroad, Price = 200 },
            new BoardSpace { Id = 36, Name = "Chance", Type = SpaceType.Chance },
            new BoardSpace { Id = 37, Name = "Park Place", Type = SpaceType.Property, Group = ColorGroup.DarkBlue, Price = 350, Rent = new[] { 35, 175, 500, 1100, 1300, 1500 }, HouseCost = 200 },
            new BoardSpace { Id = 38, Name = "Luxury Tax", Type = SpaceType.Tax, TaxAmount = 100 },
            new BoardSpace { Id = 39, Name = "Boardwalk", Type = SpaceType.Property, Group = ColorGroup.DarkBlue, Price = 400, Rent = new[] { 50, 200, 600, 1400, 1700, 2000 }, HouseCost = 200 }
        };
        
        public static BoardSpace GetSpace(int id)
        {
            if (id >= 0 && id < Spaces.Length)
                return Spaces[id];
            return null;
        }
        
        public static Color GetGroupColor(ColorGroup group)
        {
            return GroupColors.TryGetValue(group, out Color color) ? color : Color.gray;
        }
        
        public static int GetMonopolyRequirement(ColorGroup group)
        {
            return MonopolyRequirements.TryGetValue(group, out int req) ? req : 0;
        }
    }
}
