using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using YourNamespace.Services;      // DbService
using YourNamespace.Models;       // DbRoot, Food, Choice

namespace Webtest.Controllers
{
    /// <summary>
    /// หน้าที่:
    /// - Start: รับตะกร้าจากหน้า Test (JSON) -> คำนวณราคาใหม่จาก DB -> เปิดหน้า Checkout
    /// - Index: เปิดหน้า Checkout (ถ้าไม่มี model จะขึ้นรายการว่าง)
    /// - Confirm: รับฟอร์มจาก Checkout -> คำนวณซ้ำ -> สร้างผลลัพธ์ง่าย ๆ (ไปหน้า Success)
    /// </summary>
    public class CheckoutController : Controller
    {
        private readonly DbService _db;

        public CheckoutController(DbService dbService)
        {
            _db = dbService;
        }

        // ---------- 0) รับตะกร้าจากหน้า Test ----------
        [HttpPost]
        public async Task<IActionResult> Start([FromBody] CartDto? cart)
        {
            cart ??= new CartDto { ShippingType = "pickup", Items = new() };

            var db = await _db.GetDbAsync();
            if (db?.Result == null) return View("Error", "ไม่พบฐานข้อมูลเมนู");

            var foodsById = db.Result.Food
                .Where(f => f.Active && !string.IsNullOrWhiteSpace(f.FoodId))
                .ToDictionary(f => f.FoodId!, StringComparer.OrdinalIgnoreCase);

            var choicesById = db.Result.Choice
                .Where(c => c.Active && !string.IsNullOrWhiteSpace(c.ChoiceId))
                .ToDictionary(c => c.ChoiceId!, StringComparer.OrdinalIgnoreCase);

            // คำนวณใหม่อย่างปลอดภัย
            var itemsVm = new List<CheckoutItemVm>();
            foreach (var it in cart.Items)
            {
                var qty = Math.Max(1, it.Qty);
                string name = it.Name ?? "";
                decimal basePrice = 0m;

                if (!string.IsNullOrWhiteSpace(it.FoodId) && foodsById.TryGetValue(it.FoodId!, out var food))
                {
                    basePrice = food.FoodPrice;
                    if (string.IsNullOrWhiteSpace(name)) name = food.FoodName ?? "";
                }

                var options = new List<CheckoutOptionVm>();
                decimal add = 0m;
                if (it.SelectedChoiceIds != null)
                {
                    foreach (var id in it.SelectedChoiceIds.Where(s => !string.IsNullOrWhiteSpace(s)))
                    {
                        if (choicesById.TryGetValue(id!, out var ch))
                        {
                            options.Add(new CheckoutOptionVm
                            {
                                ChoiceId = ch.ChoiceId,
                                Name = ch.ChoiceName,
                                Price = ch.ChoicePrice
                            });
                            add += ch.ChoicePrice;
                        }
                    }
                }

                itemsVm.Add(new CheckoutItemVm
                {
                    FoodId = it.FoodId,
                    Name = name,
                    Qty = qty,
                    UnitPrice = basePrice + add,
                    Options = options
                });
            }

            var subtotal = itemsVm.Sum(i => i.UnitPrice * i.Qty);
            var tax = subtotal * 0.07m;
            var svc = subtotal * 0.05m;
            var total = subtotal + tax + svc;

            var vm = new CheckoutVm
            {
                // guest (กรอกใน step1)
                CustomerName = "",
                CustomerEmail = "",
                CustomerPhone = "",

                // shipping/schedule
                ShippingType = string.IsNullOrWhiteSpace(cart.ShippingType) ? "pickup" : cart.ShippingType!,
                ScheduleDate = null,
                ScheduleTime = null,

                // items & sums
                Items = itemsVm,
                Subtotal = subtotal,
                Tax = tax,
                ServiceCharge = svc,
                Total = total,
                Currency = "THB",

                SelectedPaymentMethod = null
            };

            return View("~/Views/Checkout/Index.cshtml", vm);
        }

        // ---------- 1) เปิดหน้า checkout (กรณีเข้ามาตรง ๆ) ----------
        [HttpGet]
        public IActionResult Index()
        {
            var vm = new CheckoutVm
            {
                Currency = "THB",
                ShippingType = "pickup",
                Items = new()
            };
            return View("~/Views/Checkout/Index.cshtml", vm);
        }

        // ---------- 2) ยืนยัน (กด Confirm & Pay ใน Step4) ----------
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Confirm(CheckoutConfirmForm form)
        {
            var db = await _db.GetDbAsync();
            if (db?.Result == null) return View("Error", "ไม่พบฐานข้อมูลเมนู");

            var foodsById = db.Result.Food
                .Where(f => f.Active && !string.IsNullOrWhiteSpace(f.FoodId))
                .ToDictionary(f => f.FoodId!, StringComparer.OrdinalIgnoreCase);

            var choicesById = db.Result.Choice
                .Where(c => c.Active && !string.IsNullOrWhiteSpace(c.ChoiceId))
                .ToDictionary(c => c.ChoiceId!, StringComparer.OrdinalIgnoreCase);

            // อ่าน items จาก hidden JSON แล้วคำนวณซ้ำ (กันแก้ราคา)
            var items = new List<CheckoutItemVm>();
            if (!string.IsNullOrWhiteSpace(form.ItemsJson))
            {
                var clientItems = JsonSerializer.Deserialize<List<CheckoutItemVm>>(form.ItemsJson) ?? new();
                foreach (var ci in clientItems)
                {
                    decimal basePrice = 0m;
                    string name = ci.Name ?? "";
                    if (!string.IsNullOrWhiteSpace(ci.FoodId) && foodsById.TryGetValue(ci.FoodId!, out var f))
                    {
                        basePrice = f.FoodPrice;
                        if (string.IsNullOrWhiteSpace(name)) name = f.FoodName ?? "";
                    }

                    decimal add = 0m;
                    var options = new List<CheckoutOptionVm>();
                    foreach (var opt in ci.Options ?? new())
                    {
                        if (!string.IsNullOrWhiteSpace(opt.ChoiceId) && choicesById.TryGetValue(opt.ChoiceId!, out var ch))
                        {
                            add += ch.ChoicePrice;
                            options.Add(new CheckoutOptionVm
                            {
                                ChoiceId = ch.ChoiceId,
                                Name = ch.ChoiceName,
                                Price = ch.ChoicePrice
                            });
                        }
                    }

                    items.Add(new CheckoutItemVm
                    {
                        FoodId = ci.FoodId,
                        Name = name,
                        Qty = Math.Max(1, ci.Qty),
                        UnitPrice = basePrice + add,
                        Options = options
                    });
                }
            }

            var subtotal = items.Sum(i => i.UnitPrice * i.Qty);
            var tax = subtotal * 0.07m;
            var svc = subtotal * 0.05m;
            var total = subtotal + tax + svc;

            var result = new CheckoutResultVm
            {
                OrderNumber = $"ORD-{DateTime.UtcNow:yyyyMMddHHmmss}",
                CustomerName = form.CustomerName,
                CustomerEmail = form.CustomerEmail,
                CustomerPhone = form.CustomerPhone,
                ShippingType = string.IsNullOrWhiteSpace(form.ShippingType) ? "pickup" : form.ShippingType!,
                ScheduleDate = form.ScheduleDate,
                ScheduleTime = form.ScheduleTime,
                Items = items,
                Subtotal = subtotal,
                Tax = tax,
                ServiceCharge = svc,
                Total = total,
                Currency = string.IsNullOrWhiteSpace(form.Currency) ? "THB" : form.Currency!,
                SelectedPaymentMethod = form.SelectedPaymentMethod
            };

            // NOTE: ตรงนี้จริง ๆ ควรบันทึก Order + Payment ลง DB แล้วค่อยไปหน้าจ่ายเงินจริง
            return View("~/Views/Checkout/Success.cshtml", result);
        }
    }

    // ================= ViewModels / DTOs =================

    // รับตะกร้าจากหน้า TestController
    public class CartDto
    {
        public string? ShippingType { get; set; } = "pickup";
        public List<CartItemDto> Items { get; set; } = new();
    }

    public class CartItemDto
    {
        public string? FoodId { get; set; }
        public string? Name { get; set; }
        public int Qty { get; set; } = 1;
        public List<string> SelectedChoiceIds { get; set; } = new(); // ส่งมารูปแบบ ["choiceId1","choiceId2",...]
    }

    // View Model หน้า Checkout
    public class CheckoutVm
    {
        // Step1 (guest)
        public string? CustomerName { get; set; }
        public string? CustomerEmail { get; set; }
        public string? CustomerPhone { get; set; }

        // Shipping/Schedule
        public string? ShippingType { get; set; } = "pickup";
        public DateTime? ScheduleDate { get; set; }
        public string? ScheduleTime { get; set; }

        // รายการ+ยอดรวม
        public List<CheckoutItemVm> Items { get; set; } = new();
        public decimal Subtotal { get; set; }
        public decimal Tax { get; set; }
        public decimal ServiceCharge { get; set; }
        public decimal Total { get; set; }
        public string Currency { get; set; } = "THB";

        // Step3
        public string? SelectedPaymentMethod { get; set; }
    }

    public class CheckoutItemVm
    {
        public string? FoodId { get; set; }
        public string Name { get; set; } = "";
        public int Qty { get; set; }
        public decimal UnitPrice { get; set; }
        public List<CheckoutOptionVm> Options { get; set; } = new();
    }

    public class CheckoutOptionVm
    {
        public string? ChoiceId { get; set; }
        public string? Name { get; set; }
        public decimal Price { get; set; }
    }

    // ฟอร์มยืนยัน (รับจากหน้า Checkout)
    public class CheckoutConfirmForm
    {
        public string? CustomerName { get; set; }
        public string? CustomerEmail { get; set; }
        public string? CustomerPhone { get; set; }

        public string? ShippingType { get; set; }
        public DateTime? ScheduleDate { get; set; }
        public string? ScheduleTime { get; set; }

        public string? SelectedPaymentMethod { get; set; }
        public string? Currency { get; set; } = "THB";

        // hidden JSON ของ items (serialize จาก model.Items)
        public string? ItemsJson { get; set; }
    }

    // View Model หน้า Success
    public class CheckoutResultVm
    {
        public string OrderNumber { get; set; } = "";
        public string? CustomerName { get; set; }
        public string? CustomerEmail { get; set; }
        public string? CustomerPhone { get; set; }
        public string? ShippingType { get; set; }
        public DateTime? ScheduleDate { get; set; }
        public string? ScheduleTime { get; set; }
        public List<CheckoutItemVm> Items { get; set; } = new();
        public decimal Subtotal { get; set; }
        public decimal Tax { get; set; }
        public decimal ServiceCharge { get; set; }
        public decimal Total { get; set; }
        public string Currency { get; set; } = "THB";
        public string? SelectedPaymentMethod { get; set; }
    }
}
