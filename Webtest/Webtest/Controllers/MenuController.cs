using Microsoft.AspNetCore.Mvc;
using YourNamespace.Models;
using YourNamespace.Services;
using System.Linq;

namespace YourNamespace.Controllers
{
    public class MenuController : Controller
    {
        private readonly DbService _dbService;

        public MenuController(DbService dbService)
        {
            _dbService = dbService;
        }

        public async Task<IActionResult> Index()
        {
            var db = await _dbService.GetDbAsync();
            if (db?.Result == null) return View("Error", "ไม่พบข้อมูล db");

            // ดึง shop-name จาก globalConfig
            var shopName = db.Result.GlobalConfig
                .FirstOrDefault(g => g.GlobalConfigKey != null && g.GlobalConfigKey.Equals("shop-name", StringComparison.OrdinalIgnoreCase))
                ?.GlobalConfigValue ?? "ชื่อร้านไม่ระบุ";

            // ดึงรายการอาหาร (filter active และ isShow ถ้ามี)
            var foods = db.Result.Food
                .Where(f => f.Active)   // กรองเฉพาะ active = true
                .OrderBy(f => f.FoodSorting)
                .Select(f => new MenuFoodVm
                {
                    FoodId = f.FoodId,
                    Name = f.FoodName,
                    AltName = f.FoodNameAlt,
                    Price = f.FoodPrice,
                    Description = f.FoodDesc,
                    ImageUrl = f.ImageName // ถ้าเป็น URL ใช้ตรงนี้
                })
                .ToList();

            // สร้าง dictionary สำหรับ map choice (ถ้ามี)
            var choiceDict = db.Result.Choice.ToDictionary(c => c.ChoiceId ?? "", c => c);

            var foodChoiceLookup = db.Result.FoodChoiceMap
                .Where(m => !string.IsNullOrEmpty(m.FoodId) && !string.IsNullOrEmpty(m.ChoiceId))
                .GroupBy(m => m.FoodId)
                .ToDictionary(g => g.Key, g => g.Select(x => x.ChoiceId!).ToList());

            // attach choices to VM (simple)
            foreach (var f in foods)
            {
                if (foodChoiceLookup.TryGetValue(f.FoodId ?? "", out var choiceIds))
                {
                    f.Choices = choiceIds
                        .Where(id => choiceDict.ContainsKey(id))
                        .Select(id => new ChoiceVm
                        {
                            ChoiceId = id,
                            Name = choiceDict[id].ChoiceName,
                            Price = choiceDict[id].ChoicePrice
                        }).ToList();
                }
            }

            var vm = new MenuVm { ShopName = shopName, Foods = foods };
            return View(vm);
        }
    }

    // ViewModels
    public class MenuVm
    {
        public string ShopName { get; set; } = "";
        public List<MenuFoodVm> Foods { get; set; } = new();
    }

    public class MenuFoodVm
    {
        public string? FoodId { get; set; }
        public string? Name { get; set; }
        public string? AltName { get; set; }
        public decimal Price { get; set; }
        public string? Description { get; set; }
        public string? ImageUrl { get; set; }
        public List<ChoiceVm> Choices { get; set; } = new();
    }

    public class ChoiceVm
    {
        public string? ChoiceId { get; set; }
        public string? Name { get; set; }
        public decimal Price { get; set; }
    }
}
