using Microsoft.AspNetCore.Mvc;
using System.Globalization;
using System.Text.Json.Serialization;
using Webtest.Models;
using YourNamespace.Controllers;
using YourNamespace.Models;
using YourNamespace.Services;

namespace Webtest.Controllers
{
    public class TestController : Controller
    {
        private readonly DbService _dbService;

        public TestController(DbService dbService)
        {
            _dbService = dbService;
        }

        public async Task<IActionResult> Index()
        {
            var db = await _dbService.GetDbAsync();
            if (db?.Result == null) return View("Error", "ไม่พบข้อมูล db");

            // 1) ทำ Dictionary ของ GlobalConfig
            var cfg = db.Result.GlobalConfig?
                .Where(g => !string.IsNullOrWhiteSpace(g.GlobalConfigKey))
                .GroupBy(g => g.GlobalConfigKey!, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.First().GlobalConfigValue ?? "", StringComparer.OrdinalIgnoreCase)
                ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            string Cfg(string key, string @default = "") =>
                cfg.TryGetValue(key, out var v) && !string.IsNullOrEmpty(v) ? v : @default;

            // 2) อ่านค่า config แบบสั้น
            var shopName = Cfg("shop-name", "Not specified");
            var shopPhone = Cfg("shop-phone", "No phone");
            var shopStreet = Cfg("shop-street", "No street");
            var timeStartPickup = Cfg("time-start-pickup", "No time");
            var timeEndPickup = Cfg("time-end-pickup", "No time");
            var timeStartDelivery = Cfg("time-start-delivery", "No time");
            var timeEndDelivery = Cfg("time-end-delivery", "No time");
            var timeMenuInit = Cfg("time-menu-init");
            var shippingTypeStr = Cfg("shipping-type");

            // 3) shipping ปลอดภัย
            int shipping = 0;
            int.TryParse(shippingTypeStr, out shipping);

            // 4) lat/lng ปลอดภัย
            double? lat = null, lng = null;
            if (double.TryParse(Cfg("shop-map-latitude"), NumberStyles.Any, CultureInfo.InvariantCulture, out var latVal)) lat = latVal;
            if (double.TryParse(Cfg("shop-map-longitude"), NumberStyles.Any, CultureInfo.InvariantCulture, out var lngVal)) lng = lngVal;

            // 5) FoodSet
            var foodSet = db.Result.FoodSet
                .Where(fs => fs.Active)
                .OrderBy(fs => fs.FoodSetSorting)
                .Select(fs => new FoodSetVm { FoodSetId = fs.FoodSetId, FoodSetName = fs.FoodSetName })
                .ToList();

            // 6) FoodCat
            var foodCat = db.Result.FoodCategory
                .Where(fc => fc.Active)
                .OrderBy(fc => fc.FoodCatSorting)
                .Select(fc => new FoodCatVm { FoodCatId = fc.FoodCatId, FoodCatName = fc.FoodCatName })
                .ToList();

            // 7) Foods
            var foods = db.Result.Food
                .Where(f => f.Active)
                .OrderBy(f => f.FoodSorting)
                .Select(f => new MenuFoodVm
                {
                    FoodId = f.FoodId,
                    Name = f.FoodName,
                    AltName = f.FoodNameAlt,
                    Price = f.FoodPrice,
                    Description = f.FoodDesc,
                    ImageUrl = f.ImageName,
                    FoodSetId = f.FoodSetId,
                    FoodCatId = f.FoodCatId
                })
                .ToList();

            // 8) ChoiceOption
            var choiceOption = db.Result.ChoiceOption
                .Where(co => co.Active)
                .OrderBy(co => co.ChoiceSorting)
                .Select(co => new ChoiceOptionVm
                {
                    ChoiceOptionId = co.ChoiceOptionId,
                    ChoiceOptionName = co.ChoiceOptionName,
                    ChoiceRequire = co.ChoiceRequire,
                    ChoiceMulti = co.ChoiceMulti,
                    MaxChoice = co.MaxChoice
                })
                .ToList();

            // 9) สร้าง dict Choice (กัน null/ซ้ำ)
            var choiceDict = db.Result.Choice
                .Where(c => !string.IsNullOrWhiteSpace(c.ChoiceId))
                .GroupBy(c => c.ChoiceId!)
                .ToDictionary(g => g.Key, g => g.First());

            // 10) Map Food->ChoiceIds (ตัด null ออก)
            var foodChoiceLookup = db.Result.FoodChoiceMap
                .Where(m => !string.IsNullOrWhiteSpace(m.FoodId) && !string.IsNullOrWhiteSpace(m.ChoiceId))
                .GroupBy(m => m.FoodId!)
                .ToDictionary(g => g.Key, g => g.Select(x => x.ChoiceId!).ToList());

            // 11) Attach Choices ให้ foods (พร้อม sort)
            foreach (var f in foods)
            {
                if (string.IsNullOrWhiteSpace(f.FoodId)) continue;
                if (!foodChoiceLookup.TryGetValue(f.FoodId, out var choiceIds)) continue;

                f.Choices = choiceIds
                    .Where(id => !string.IsNullOrWhiteSpace(id) && choiceDict.ContainsKey(id))
                    .Select(id => choiceDict[id])
                    .OrderBy(c => c.ChoiceSorting)
                    .ThenBy(c => c.ChoiceName)
                    .Select(c => new ChoiceVm
                    {
                        ChoiceId = c.ChoiceId,
                        ChoiceOptionId = c.ChoiceOptionId,
                        Name = c.ChoiceName,
                        Price = c.ChoicePrice
                    })
                    .ToList();
            }

            // 12) TimeMenu (เรียบง่าย)
            var simpleList = db.Result.TbTimeMenu
                .Select(t => new SimpleTimeMenu
                {
                    Day = t.Day,
                    TimeStart = t.TimeStart,
                    TimeEnd = t.TimeEnd,
                    Active = t.Active
                })
                .ToList();

            // 13) ==== เพิ่มส่วน Icon / FoodIconMap =====

            // โหลด icons (กรอง Active = true)
            var icons = (db.Result.Icon ?? new List<Icon>())
                .Where(i => i.Active)
                .Select(i => new IconVm
                {
                    IconId = i.IconId,
                    IconName = i.IconName,
                    IconImage = i.IconImage,
                    HexColor = i.HexColor,
                    IsFocus = i.IsFocus,
                    Active = i.Active,
                    IsShowText = i.IsShowText
                })
                .ToList();

            // โหลด mapping (เรียงตาม iconSorting)
            var foodIconMaps = (db.Result.FoodIconMap ?? new List<FoodIconMap>())
                .Where(m => !string.IsNullOrWhiteSpace(m.FoodId) && !string.IsNullOrWhiteSpace(m.IconId))
                .Select(m => new FoodIconMapVm
                {
                    FoodIconMapId = m.FoodIconMapId,
                    FoodId = m.FoodId,
                    IconId = m.IconId,
                    IconSorting = m.IconSorting
                })
                .OrderBy(m => m.IconSorting)
                .ToList();

            // ทำ lookup: FoodId -> List<IconId> (เรียงแล้ว)
            var iconLookupByFood = foodIconMaps
                .GroupBy(m => m.FoodId!)
                .ToDictionary(
                    g => g.Key,
                    g => g.OrderBy(x => x.IconSorting).Select(x => x.IconId!).ToList()
                );

            // dict ไว้ map IconId -> IconVm
            var iconDict = icons
                .Where(i => !string.IsNullOrWhiteSpace(i.IconId))
                .GroupBy(i => i.IconId!)
                .ToDictionary(g => g.Key, g => g.First());

            // แนบไอคอนให้กับอาหารแต่ละรายการ
            foreach (var f in foods)
            {
                if (string.IsNullOrWhiteSpace(f.FoodId)) continue;
                if (!iconLookupByFood.TryGetValue(f.FoodId, out var iconIds)) continue;

                f.Icons = iconIds
                    .Where(id => !string.IsNullOrWhiteSpace(id) && iconDict.ContainsKey(id))
                    .Select(id => iconDict[id])
                    .ToList();
            }

            var vm = new MenuVm
            {
                ShopLatitude = lat,
                ShopLongitude = lng,
                ShopName = shopName,
                ShopPhone = shopPhone,
                ShopStreet = shopStreet,
                TimeStartPickup = timeStartPickup,
                TimeEndPickup = timeEndPickup,
                TimeStartDelivery = timeStartDelivery,
                TimeEndDelivery = timeEndDelivery,
                TimeMenuInit = timeMenuInit ?? "",
                ShippingType = shipping,
                ToDay = DateTime.Now.DayOfWeek.ToString(),
                Foods = foods,
                SimpleList = simpleList,
                FoodSet = foodSet,
                FoodCat = foodCat,
                ChoiceOption = choiceOption,

                // === เพิ่มสำหรับเรียกใช้ใน View ได้เลย ===
                Icons = icons,
                FoodIconMaps = foodIconMaps
            };

            return View(vm);
        }
    }

    // ==================== ViewModels ====================

    public class MenuVm
    {
        public string ShopName { get; set; } = "";
        public string ShopPhone { get; set; } = "";
        public string ShopStreet { get; set; } = "";
        public string TimeStartPickup { get; set; } = "";
        public string TimeEndPickup { get; set; } = "";
        public string TimeStartDelivery { get; set; } = "";
        public string TimeEndDelivery { get; set; } = "";
        public string ToDay { get; set; } = "";
        public string TimeMenuInit { get; set; } = "";
        public List<MenuFoodVm> Foods { get; set; } = new();
        public List<FoodSetVm> FoodSet { get; set; } = new();
        public List<FoodCatVm> FoodCat { get; set; } = new();
        public List<SimpleTimeMenu> SimpleList { get; set; } = new();
        public List<ChoiceOptionVm> ChoiceOption { get; set; } = new();
        public double? ShopLatitude { get; set; }
        public double? ShopLongitude { get; set; }
        public int ShippingType { get; set; }

        // === เพิ่มสำหรับ Icon / Mapping ===
        public List<IconVm> Icons { get; set; } = new();
        public List<FoodIconMapVm> FoodIconMaps { get; set; } = new();
    }

    public class SimpleTimeMenu
    {
        public string? Day { get; set; }
        public string? TimeStart { get; set; }
        public string? TimeEnd { get; set; }
        public bool Active { get; set; }
    }

    public class FoodSetVm
    {
        public string? FoodSetId { get; set; }
        public string? FoodSetName { get; set; }
    }

    public class FoodCatVm
    {
        public string? FoodCatId { get; set; }
        public string? FoodCatName { get; set; }
    }

    public class MenuFoodVm
    {
        public string? FoodId { get; set; }
        public string? Name { get; set; }
        public string? AltName { get; set; }
        public decimal Price { get; set; }
        public string? Description { get; set; }
        public string? ImageUrl { get; set; }
        public string? FoodSetId { get; set; }
        public string? FoodCatId { get; set; }
        public List<ChoiceVm> Choices { get; set; } = new();

        // === แนบไอคอนของอาหารไว้ให้เรียกใน View ได้เลย ===
        public List<IconVm> Icons { get; set; } = new();
    }

    public class ChoiceVm
    {
        public string? ChoiceId { get; set; }
        public string? ChoiceOptionId { get; set; }
        public string? Name { get; set; }
        public decimal Price { get; set; }
    }

    public class ChoiceOptionVm
    {
        public string? ChoiceOptionId { get; set; }
        public string? ChoiceOptionName { get; set; }
        public bool ChoiceRequire { get; set; }
        public bool ChoiceMulti { get; set; }
        public int MaxChoice { get; set; }
    }

    // === ใหม่: สำหรับ Icon ===
    public class IconVm
    {
        public string? IconId { get; set; }
        public string? IconName { get; set; }
        public string? IconImage { get; set; }
        public string? HexColor { get; set; }
        public bool IsFocus { get; set; }
        public bool Active { get; set; }
        public bool IsShowText { get; set; }
    }

    // === ใหม่: สำหรับ Mapping Food <-> Icon ===
    public class FoodIconMapVm
    {
        public string? FoodIconMapId { get; set; }
        public string? FoodId { get; set; }
        public string? IconId { get; set; }
        public int IconSorting { get; set; }
    }
}
