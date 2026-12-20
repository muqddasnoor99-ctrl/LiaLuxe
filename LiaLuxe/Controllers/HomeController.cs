using Microsoft.AspNetCore.Authorization;
using LiaLuxe.Data;
using LiaLuxe.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

namespace LiaLuxe.Controllers
{
    public class HomeController : Controller
    {
        private readonly AppDbContext _context;

        public HomeController(AppDbContext context)
        {
            _context = context;
        }
        public IActionResult Index()
        {
            return View();
        }
            public IActionResult Welcome()
        {
            return View();
        
        }
        public IActionResult Collections()
        {
            return View();
        }


        public IActionResult Products(string category, string search, string sort)
        {
            var query = _context.Products
                .Include(p => p.Category)
                .Where(p => p.CategoryId != 6)
                .AsQueryable();

            if (!string.IsNullOrEmpty(category))
            {
                query = query.Where(p => p.Category != null &&
                                         p.Category.Name == category);
            }

            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(p =>
                    p.Name.Contains(search) ||
                    (p.Description != null &&
                     p.Description.Contains(search)));
            }

            switch (sort)
            {
                case "price_low":
                    query = query.OrderBy(p => p.Price);
                    break;

                case "price_high":
                    query = query.OrderByDescending(p => p.Price);
                    break;

                case "name":
                    query = query.OrderBy(p => p.Name);
                    break;

                default:
                    query = query.OrderBy(p => p.Id);
                    break;
            }

            var products = query.ToList();

            ViewBag.Category = category ?? "All Products";
            ViewBag.Search = search;
            ViewBag.Sort = sort;

            return View(products);
        }


        public IActionResult ProductDetails(int id)
        {
            var product = _context.Products
                .FirstOrDefault(p => p.Id == id);

            if (product == null)
            {
                return NotFound();
            }

            ViewBag.Id = product.Id;
            ViewBag.Name = product.Name;
            ViewBag.Price = product.Price;
            ViewBag.Image = product.ImageUrl;
            ViewBag.Description = product.Description;
            ViewBag.StockQuantity = product.StockQuantity;

            // Load customer reviews for this product
            ViewBag.Reviews = _context.Reviews
                .Where(r => r.ProductId == id)
                .OrderByDescending(r => r.ReviewDate)
                .ToList();

            return View();
        }


        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public IActionResult AddReview(int productId, int rating, string comment)
        {
            if (rating < 1 || rating > 5 || string.IsNullOrWhiteSpace(comment))
            {
                TempData["ReviewMessage"] = "Please select a rating and write a review.";
                return RedirectToAction("ProductDetails", new { id = productId });
            }

            var product = _context.Products.Find(productId);

            if (product == null)
            {
                return NotFound();
            }

            var review = new Review
            {
                ProductId = productId,
                CustomerEmail = User.Identity?.Name ?? "",
                CustomerName = User.Identity?.Name ?? "Customer",
                Rating = rating,
                Comment = comment,
                ReviewDate = DateTime.Now
            };

            _context.Reviews.Add(review);
            _context.SaveChanges();

            TempData["ReviewMessage"] = "Thank you! Your review has been submitted.";

            return RedirectToAction("ProductDetails", new { id = productId });
        }


        public IActionResult Cart()
        {
            return View();
        }
        public IActionResult Contact()
        {
            return View();
        }
        public IActionResult About()
        {
            return View();
        }
        public IActionResult Checkout()
        {
            return View();
        }
        [Authorize]
        public IActionResult MyOrders()
        {
            var email = User.Identity?.Name;

            var orders = _context.Orders
                .Where(o => o.Email == email)
                .OrderByDescending(o => o.OrderDate)
                .ToList();

            return View(orders);
        }

        [HttpPost]
        public IActionResult PlaceOrder([FromBody] CheckoutRequest request)
        {
            if (request == null || request.Items == null || !request.Items.Any())
            {
                return BadRequest(new { message = "Your cart is empty." });
            }

            using var transaction = _context.Database.BeginTransaction();

            try
            {
                // Combine duplicate products in the cart
                var groupedItems = request.Items
                    .GroupBy(item => item.Id)
                    .Select(g => new
                    {
                        Id = g.Key,
                        Quantity = g.Sum(x => x.Quantity)
                    })
                    .ToList();

                // Check stock before placing order
                foreach (var item in groupedItems)
                {
                    var product = _context.Products.FirstOrDefault(p => p.Id == item.Id);

                    if (product == null || item.Quantity <= 0)
                    {
                        transaction.Rollback();
                        return BadRequest(new { message = "Invalid product or quantity." });
                    }

                    if (product.StockQuantity < item.Quantity)
                    {
                        transaction.Rollback();
                        return BadRequest(new
                        {
                            message = product.Name + " has only " +
                                      product.StockQuantity + " items available."
                        });
                    }
                }

                var order = new Order
                {
                    CustomerName = request.CustomerName,
                    Email = request.Email,
                    Phone = request.Phone,
                    Address = request.Address,
                    OrderDate = DateTime.Now,
                    PaymentMethod = "Cash on Delivery",
                    Status = "Pending"
                };

                _context.Orders.Add(order);
                _context.SaveChanges();

                decimal total = 0;

                foreach (var item in groupedItems)
                {
                    var product = _context.Products.First(p => p.Id == item.Id);

                    var orderItem = new OrderItem
                    {
                        OrderId = order.Id,
                        ProductId = product.Id,
                        Quantity = item.Quantity,
                        Price = product.Price
                    };

                    total += product.Price * item.Quantity;

                    product.StockQuantity -= item.Quantity;

                    _context.OrderItems.Add(orderItem);
                }

                order.TotalAmount = total;

                _context.SaveChanges();
                transaction.Commit();

                return Ok(new
                {
                    message = "Your order has been placed successfully!",
                    orderId = order.Id
                });
            }
            catch
            {
                transaction.Rollback();

                return StatusCode(500, new
                {
                    message = "Unable to save your order."
                });
            }
        }
        [Authorize(Roles = "Admin")]
        public IActionResult AdminOrders()
             {
            var orders = _context.Orders
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
                .OrderByDescending(o => o.OrderDate)
                .ToList();

            return View(orders);
        }
        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public IActionResult UpdateOrderStatus(int id, string status)
        {
            var allowedStatuses = new[]
            {
                "Pending",
                "Processing",
                "Completed",
                "Cancelled"
            };

            if (!allowedStatuses.Contains(status))
            {
                return BadRequest("Invalid order status.");
            }

            var order = _context.Orders.Find(id);

            if (order == null)
            {
                return NotFound();
            }

            order.Status = status;
            _context.SaveChanges();

            return RedirectToAction("AdminOrders");
        }
        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
