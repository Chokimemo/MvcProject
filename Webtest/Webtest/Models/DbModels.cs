using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace YourNamespace.Models
{
    public class DbRoot
    {
        [JsonPropertyName("result")]
        public Result? Result { get; set; }
    }

    public class Result
    {
        [JsonPropertyName("globalConfig")]
        public List<GlobalConfig> GlobalConfig { get; set; } = new();

        [JsonPropertyName("choice")]
        public List<Choice> Choice { get; set; } = new();

        [JsonPropertyName("choiceOption")]
        public List<ChoiceOption> ChoiceOption { get; set; } = new();

        [JsonPropertyName("food")]
        public List<Food> Food { get; set; } = new();

        [JsonPropertyName("foodChoiceMap")]
        public List<FoodChoiceMap> FoodChoiceMap { get; set; } = new();

        [JsonPropertyName("foodSet")]
        public List<FoodSet> FoodSet { get; set; } = new();

        [JsonPropertyName("foodCategory")]
        public List<FoodCategory> FoodCategory { get; set; } = new();

        [JsonPropertyName("timeMenu")]
        public List<TimeMenu> TbTimeMenu { get; set; } = new();

        [JsonPropertyName("foodIconMap")]
        public List<FoodIconMap> FoodIconMap { get; set; } = new();

        [JsonPropertyName("icon")]
        public List<Icon> Icon { get; set; } = new();
    }

    public class GlobalConfig
    {
        [JsonPropertyName("globalConfigKey")]
        public string? GlobalConfigKey { get; set; }

        [JsonPropertyName("globalConfigValue")]
        public string? GlobalConfigValue { get; set; }

        [JsonPropertyName("globalConfigDesc")]
        public string? GlobalConfigDesc { get; set; }
    }

    public class Choice
    {
        [JsonPropertyName("choiceId")]
        public string? ChoiceId { get; set; }

        [JsonPropertyName("choiceName")]
        public string? ChoiceName { get; set; }

        [JsonPropertyName("choicePrice")]
        public decimal ChoicePrice { get; set; }

        [JsonPropertyName("choiceOptionId")]
        public string? ChoiceOptionId { get; set; }

        [JsonPropertyName("choiceSorting")]
        public int ChoiceSorting { get; set; }

        [JsonPropertyName("active")]
        public bool Active { get; set; }
    }

    public class ChoiceOption
    {
        [JsonPropertyName("choiceOptionId")]
        public string? ChoiceOptionId { get; set; }

        [JsonPropertyName("choiceOptionName")]
        public string? ChoiceOptionName { get; set; }

        [JsonPropertyName("choiceRequire")]
        public bool ChoiceRequire { get; set; }

        [JsonPropertyName("choiceMulti")]
        public bool ChoiceMulti { get; set; }

        [JsonPropertyName("choiceSorting")]
        public int ChoiceSorting { get; set; }

        [JsonPropertyName("maxChoice")]
        public int MaxChoice { get; set; }

        [JsonPropertyName("active")]
        public bool Active { get; set; }
    }

    public class Food
    {
        [JsonPropertyName("foodId")]
        public string? FoodId { get; set; }

        [JsonPropertyName("foodName")]
        public string? FoodName { get; set; }

        [JsonPropertyName("foodNameAlt")]
        public string? FoodNameAlt { get; set; }

        [JsonPropertyName("foodPrice")]
        public decimal FoodPrice { get; set; }

        [JsonPropertyName("foodDesc")]
        public string? FoodDesc { get; set; }

        [JsonPropertyName("foodSorting")]
        public int FoodSorting { get; set; }

        [JsonPropertyName("active")]
        public bool Active { get; set; }

        [JsonPropertyName("imageName")]
        public string? ImageName { get; set; }

        [JsonPropertyName("imageNameString")]
        public string? ImageNameString { get; set; }

        [JsonPropertyName("foodSetId")]
        public string? FoodSetId { get; set; }

        [JsonPropertyName("foodCatId")]
        public string? FoodCatId { get; set; }

        // ขยายฟิลด์เพิ่มได้ตามไฟล์จริง
    }

    public class FoodChoiceMap
    {
        [JsonPropertyName("foodChoiceMapId")]
        public string? FoodChoiceMapId { get; set; }

        [JsonPropertyName("foodId")]
        public string? FoodId { get; set; }

        [JsonPropertyName("choiceId")]
        public string? ChoiceId { get; set; }

        [JsonPropertyName("choiceOptionId")]
        public string? ChoiceOptionId { get; set; }
    }

    public class FoodSet
    {
        [JsonPropertyName("foodSetId")]
        public string? FoodSetId { get; set; }

        [JsonPropertyName("foodSetName")]
        public string? FoodSetName { get; set; }

        [JsonPropertyName("foodSetSorting")]
        public int FoodSetSorting { get; set; }

        [JsonPropertyName("active")]
        public bool Active { get; set; }
    }

    public class FoodCategory
    {
        [JsonPropertyName("foodCatId")]
        public string? FoodCatId { get; set; }

        [JsonPropertyName("foodCatName")]
        public string? FoodCatName { get; set; }

        [JsonPropertyName("foodCatSorting")]
        public int FoodCatSorting { get; set; }

        [JsonPropertyName("active")]
        public bool Active { get; set; }
    }

    public class TimeMenu
    {
        [JsonPropertyName("day")]
        public string? Day { get; set; }

        [JsonPropertyName("timeStartPmAm")]
        public string? TimeStart { get; set; }

        [JsonPropertyName("timeEndPmAm")]
        public string? TimeEnd { get; set; }

        [JsonPropertyName("active")]
        public bool Active { get; set; }
    }

    public class FoodIconMap
    {
        [JsonPropertyName("foodIconMapId")]
        public string? FoodIconMapId { get; set; }

        [JsonPropertyName("foodId")]
        public string? FoodId { get; set; }

        [JsonPropertyName("iconId")]
        public string? IconId { get; set; }

        [JsonPropertyName("iconSorting")]
        public int IconSorting { get; set; }
    }

    public class Icon
    {
        [JsonPropertyName("iconId")]
        public string? IconId { get; set; }

        [JsonPropertyName("iconName")]
        public string? IconName { get; set; }

        [JsonPropertyName("iconImage")]
        public string? IconImage { get; set; }

        [JsonPropertyName("hexColor")]
        public string? HexColor { get; set; }

        [JsonPropertyName("isFocus")]
        public bool IsFocus { get; set; }

        [JsonPropertyName("active")]
        public bool Active { get; set; }

        [JsonPropertyName("isShowText")]
        public bool IsShowText { get; set; }
    }
}
