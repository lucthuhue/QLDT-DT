using Microsoft.EntityFrameworkCore;
using QLDT_DT.Models;

namespace QLDT_DT.Data
{
    public static class DbInitializer
    {
        public static async Task InitializeAsync(QLDTContext context)
        {
            // Tự động tạo bảng nếu chưa có
            await context.Database.EnsureCreatedAsync();

            // Tự động bổ sung cột mới nếu CSDL QLDT_DB đã tồn tại từ trước
            await EnsureSchemaUpToDateAsync(context);

            // Nếu chưa có dữ liệu sản phẩm thì seed toàn bộ từ đầu
            if (!await context.Products.AnyAsync())
            {

            // 1. SEED DANH MỤC (CATEGORIES)
            var categories = new List<Category>
            {
                new Category { Name = "Điện thoại thông minh", Slug = "dien-thoai-thong-minh", Icon = "bi-phone", DisplayOrder = 1, Description = "Smartphone chính hãng Apple, Samsung, Xiaomi, OPPO giá tốt nhất" },
                new Category { Name = "Laptop & Ultrabook", Slug = "laptop-ultrabook", Icon = "bi-laptop", DisplayOrder = 2, Description = "Laptop văn phòng mỏng nhẹ, Gaming và Workstation cao cấp" },
                new Category { Name = "Máy tính bảng (Tablet)", Slug = "may-tinh-bang", Icon = "bi-tablet", DisplayOrder = 3, Description = "iPad, Samsung Tab và Xiaomi Pad phục vụ học tập, giải trí" },
                new Category { Name = "Đồng hồ thông minh", Slug = "dong-ho-thong-minh", Icon = "bi-smartwatch", DisplayOrder = 4, Description = "Apple Watch, Galaxy Watch đo nhịp tim, thể thao cao cấp" },
                new Category { Name = "Âm thanh & Tai nghe", Slug = "am-thanh-tai-nghe", Icon = "bi-headphones", DisplayOrder = 5, Description = "Tai nghe True Wireless chống ồn, loa Bluetooth Marshall, Sony" },
                new Category { Name = "Phụ kiện cao cấp", Slug = "phu-kien-cao-cap", Icon = "bi-plug", DisplayOrder = 6, Description = "Củ sạc GaN Anker, cáp Thunderbolt, chuột công thái học" }
            };
            await context.Categories.AddRangeAsync(categories);
            await context.SaveChangesAsync();

            // 2. SEED THƯƠNG HIỆU (BRANDS)
            var brands = new List<Brand>
            {
                new Brand { Name = "Apple", OriginCountry = "Mỹ", Description = "Thương hiệu công nghệ hàng đầu thế giới với iPhone, iPad, Mac", LogoUrl = "https://cdn.jsdelivr.net/gh/devicons/devicon/icons/apple/apple-original.svg" },
                new Brand { Name = "Samsung", OriginCountry = "Hàn Quốc", Description = "Tập đoàn công nghệ dẫn đầu màn hình gập và điện thoại Android", LogoUrl = "https://upload.wikimedia.org/wikipedia/commons/2/24/Samsung_Logo.svg" },
                new Brand { Name = "Xiaomi", OriginCountry = "Trung Quốc", Description = "Điện thoại cấu hình đỉnh cao, camera Leica và hệ sinh thái thông minh", LogoUrl = "https://upload.wikimedia.org/wikipedia/commons/a/ae/Xiaomi_logo_%282021-%29.svg" },
                new Brand { Name = "OPPO", OriginCountry = "Trung Quốc", Description = "Dẫn đầu công nghệ camera chụp ảnh chân dung và sạc siêu tốc SuperVOOC", LogoUrl = "https://upload.wikimedia.org/wikipedia/commons/b/b8/OPPO_Logo.svg" },
                new Brand { Name = "Sony", OriginCountry = "Nhật Bản", Description = "Chuyên gia âm thanh Hi-Res, cảm biến hình ảnh và tai nghe chống ồn đỉnh cao", LogoUrl = "https://upload.wikimedia.org/wikipedia/commons/c/ca/Sony_logo.svg" },
                new Brand { Name = "ASUS", OriginCountry = "Đài Loan", Description = "Laptop gaming ROG và ultrabook Zenbook hàng đầu thị trường", LogoUrl = "https://upload.wikimedia.org/wikipedia/commons/2/2e/ASUS_Logo.svg" },
                new Brand { Name = "Anker", OriginCountry = "Mỹ", Description = "Thương hiệu phụ kiện sạc nhanh GaN và pin dự phòng số 1 thế giới", LogoUrl = "https://upload.wikimedia.org/wikipedia/commons/thumb/1/1d/Anker_logo.svg/1200px-Anker_logo.svg.png" },
                new Brand { Name = "Marshall", OriginCountry = "Anh", Description = "Huyền thoại âm thanh Rock n Roll với thiết kế cổ điển sang trọng", LogoUrl = "https://upload.wikimedia.org/wikipedia/commons/thumb/d/d4/Marshall_logo.svg/1280px-Marshall_logo.svg.png" }
            };
            await context.Brands.AddRangeAsync(brands);
            await context.SaveChangesAsync();

            // 3. SEED NHÀ CUNG CẤP (SUPPLIERS)
            var suppliers = new List<Supplier>
            {
                new Supplier { Name = "Synnex FPT Distribution", ContactPerson = "Nguyễn Văn Thắng", PhoneNumber = "02473006666", Email = "contact@fpt.synnex.com.vn", Address = "Tòa nhà FPT, Cầu Giấy, Hà Nội" },
                new Supplier { Name = "Công ty TNHH Điện tử Samsung Vina", ContactPerson = "Lê Hồng Minh", PhoneNumber = "02839157310", Email = "b2b.support@samsung.com", Address = "Bitexco Financial Tower, Quận 1, TP. HCM" },
                new Supplier { Name = "Digiworld Corporation (DGW)", ContactPerson = "Trần Thanh Bình", PhoneNumber = "02839290059", Email = "info@digiworld.com.vn", Address = "195 Cô Bắc, Quận 1, TP. HCM" },
                new Supplier { Name = "Sony Electronics Vietnam", ContactPerson = "Phạm Quang Dũng", PhoneNumber = "1800588885", Email = "sev.support@sony.com", Address = "Tầng 6, Landmark 81, Bình Thạnh, TP. HCM" }
            };
            await context.Suppliers.AddRangeAsync(suppliers);
            await context.SaveChangesAsync();

            // 4. SEED TÀI KHOẢN NGƯỜI DÙNG (USERS)
            var users = new List<User>
            {
                new User
                {
                    Username = "admin",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin@123"),
                    FullName = "Quản Trị Viên TechCare",
                    Email = "admin@techcare.vn",
                    PhoneNumber = "0988888888",
                    Role = "Admin",
                    Department = "Ban Giám Đốc",
                    IsActive = true
                },
                new User
                {
                    Username = "nhanvien",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("Staff@123"),
                    FullName = "Nguyễn Thu Hà (Thu Ngân POS)",
                    Email = "ha.nt@techcare.vn",
                    PhoneNumber = "0977777777",
                    Role = "Staff",
                    Department = "Bán hàng & POS",
                    IsActive = true
                },
                new User
                {
                    Username = "khachhang",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("User@123"),
                    FullName = "Trần Minh Hoàng",
                    Email = "hoang.tm@gmail.com",
                    PhoneNumber = "0912345678",
                    Role = "Customer",
                    Department = "Khách hàng thân thiết",
                    IsActive = true
                }
            };
            await context.Users.AddRangeAsync(users);
            await context.SaveChangesAsync();

            // 5. SEED KHÁCH HÀNG (CUSTOMERS)
            var customer = new Customer
            {
                FullName = "Trần Minh Hoàng",
                PhoneNumber = "0912345678",
                Email = "hoang.tm@gmail.com",
                Address = "Toà Landmark 4, Vinhomes Central Park, Bình Thạnh, TP. HCM"
            };
            await context.Customers.AddAsync(customer);
            await context.SaveChangesAsync();

            // 6. SEED SẢN PHẨM CÔNG NGHỆ CHÍNH HÃNG (PRODUCTS)
            var catPhone = categories[0].Id;
            var catLaptop = categories[1].Id;
            var catTablet = categories[2].Id;
            var catWatch = categories[3].Id;
            var catAudio = categories[4].Id;
            var catAccessory = categories[5].Id;

            var brandApple = brands[0].Id;
            var brandSamsung = brands[1].Id;
            var brandXiaomi = brands[2].Id;
            var brandOppo = brands[3].Id;
            var brandSony = brands[4].Id;
            var brandAsus = brands[5].Id;
            var brandAnker = brands[6].Id;
            var brandMarshall = brands[7].Id;

            var products = new List<Product>
            {
                new Product
                {
                    Name = "iPhone 16 Pro Max 256GB",
                    Slug = "iphone-16-pro-max-256gb",
                    SKU = "APL-IP16PM-256",
                    CategoryId = catPhone,
                    BrandId = brandApple,
                    OriginalPrice = 34990000,
                    SalePrice = 33490000,
                    CostPrice = 30500000,
                    StockQuantity = 45,
                    WarrantyMonths = 12,
                    ImageUrl = "/images/products/iphone-16-pro-max.png",
                    ShortDescription = "Khung viền Titan sa mạc tuyệt đẹp, chip A18 Pro 3nm đỉnh cao và Nút Điều Khiển Camera (Camera Control).",
                    FullDescription = "iPhone 16 Pro Max sở hữu màn hình Super Retina XDR 6.9 inch lớn nhất từ trước đến nay, viền màn hình siêu mỏng, tần số quét ProMotion 120Hz. Trang bị vi xử lý Apple A18 Pro mang đến hiệu năng đồ họa cực mạnh, hỗ trợ Apple Intelligence toàn diện. Camera chính Fusion 48MP thế hệ thứ hai, camera góc siêu rộng 48MP và camera tele 5x Tetraprism đem lại chất lượng nhiếp ảnh chuẩn studio điện ảnh.",
                    Screen = "6.9 inch Super Retina XDR OLED, 120Hz ProMotion, 2000 nits đỉnh",
                    CPU = "Apple A18 Pro (3nm thế hệ thứ 2), 6 nhân CPU & 6 nhân GPU",
                    RAM = "8GB LPDDR5X",
                    Storage = "256GB NVMe siêu tốc",
                    Camera = "Chính 48MP OIS + Góc siêu rộng 48MP + Tele 12MP 5x quang học; Selfie 12MP TrueDepth",
                    Battery = "4.685 mAh, Sạc nhanh 30W có dây, MagSafe 25W, Qi2",
                    Color = "Titan Sa Mạc (Desert Titanium)",
                    IsFeatured = true,
                    IsNew = true,
                    IsActive = true
                },
                new Product
                {
                    Name = "iPhone 16 Pro 128GB",
                    Slug = "iphone-16-pro-128gb",
                    SKU = "APL-IP16P-128",
                    CategoryId = catPhone,
                    BrandId = brandApple,
                    OriginalPrice = 28990000,
                    SalePrice = 27990000,
                    CostPrice = 25200000,
                    StockQuantity = 38,
                    WarrantyMonths = 12,
                    ImageUrl = "/images/products/iphone-16-pro.png",
                    ShortDescription = "Màn hình 6.3 inch gọn gàng, vi xử lý A18 Pro, camera zoom quang học 5x đẳng cấp.",
                    FullDescription = "iPhone 16 Pro hội tụ toàn bộ sức mạnh cao cấp nhất trong một thiết kế vừa vặn 6.3 inch. Khung Titanium Grade 5 bền bỉ và nhẹ hơn, trang bị Camera Control chuyên dụng, hỗ trợ quay video 4K 120fps Dolby Vision cho các nhà sáng tạo nội dung chuyên nghiệp.",
                    Screen = "6.3 inch Super Retina XDR OLED, 120Hz ProMotion, Dynamic Island",
                    CPU = "Apple A18 Pro (3nm)",
                    RAM = "8GB",
                    Storage = "128GB",
                    Camera = "48MP + 48MP + 12MP (Zoom quang 5x), Selfie 12MP",
                    Battery = "3.582 mAh, Sạc nhanh 30W, MagSafe",
                    Color = "Titan Tự Nhiên (Natural Titanium)",
                    IsFeatured = true,
                    IsNew = true,
                    IsActive = true
                },
                new Product
                {
                    Name = "Samsung Galaxy S24 Ultra 12GB/256GB",
                    Slug = "samsung-galaxy-s24-ultra-256gb",
                    SKU = "SAM-S24U-256",
                    CategoryId = catPhone,
                    BrandId = brandSamsung,
                    OriginalPrice = 31990000,
                    SalePrice = 27490000,
                    CostPrice = 24500000,
                    StockQuantity = 50,
                    WarrantyMonths = 12,
                    ImageUrl = "/images/products/samsung-s24-ultra.jpg",
                    ShortDescription = "Trải nghiệm quyền năng Galaxy AI toàn diện, bút S-Pen thông minh và camera mắt thần 200MP.",
                    FullDescription = "Galaxy S24 Ultra mở ra kỷ nguyên mới với Galaxy AI tích hợp: Khoanh tròn để tìm kiếm trên Google (Circle to Search), Phiên dịch cuộc gọi trực tiếp hai chiều (Live Translate), Trợ lý Note và Trợ lý chỉnh ảnh chuyên nghiệp. Khung vỏ Titanium cao cấp cùng kính Corning Gorilla Armor chống lóa đỉnh cao bảo vệ màn hình 6.8 inch phẳng hoàn mỹ.",
                    Screen = "6.8 inch Dynamic AMOLED 2X, QHD+ (3120x1440), 120Hz, 2600 nits, Kính chống lóa Gorilla Armor",
                    CPU = "Snapdragon 8 Gen 3 for Galaxy (4nm ép xung 3.39GHz)",
                    RAM = "12GB LPDDR5X",
                    Storage = "256GB UFS 4.0",
                    Camera = "Chính 200MP OIS f/1.7 + Tele 50MP 5x quang + Tele 10MP 3x + Góc siêu rộng 12MP; Selfie 12MP AI",
                    Battery = "5.000 mAh, Sạc nhanh siêu tốc 45W, Sạc không dây 15W, Chia sẻ pin không dây",
                    Color = "Xám Titan (Titanium Gray)",
                    IsFeatured = true,
                    IsNew = true,
                    IsActive = true
                },
                new Product
                {
                    Name = "Samsung Galaxy Z Fold6 12GB/256GB",
                    Slug = "samsung-galaxy-z-fold6-256gb",
                    SKU = "SAM-ZFOLD6-256",
                    CategoryId = catPhone,
                    BrandId = brandSamsung,
                    OriginalPrice = 43990000,
                    SalePrice = 40990000,
                    CostPrice = 37000000,
                    StockQuantity = 22,
                    WarrantyMonths = 12,
                    ImageUrl = "/images/products/samsung-zfold6.jpg",
                    ShortDescription = "Điện thoại màn hình gập mỏng nhẹ nhất dòng Fold, tích hợp Galaxy AI và bản lề Flex Hinge thế hệ mới.",
                    FullDescription = "Samsung Galaxy Z Fold6 tái định nghĩa trải nghiệm đa nhiệm với thiết kế vuông vức sắc nét, mỏng chỉ 12.1mm khi gập. Màn hình ngoài 6.3 inch tỷ lệ chuẩn và màn hình chính 7.6 inch rực rỡ, hỗ trợ làm việc với 3 ứng dụng cùng lúc và tận dụng tối đa sức mạnh của bút S-Pen Fold Edition.",
                    Screen = "Chính 7.6\" Dynamic AMOLED 2X + Phụ 6.3\" 120Hz thích ứng, 2600 nits đỉnh",
                    CPU = "Snapdragon 8 Gen 3 for Galaxy",
                    RAM = "12GB",
                    Storage = "256GB",
                    Camera = "50MP Dual Pixel OIS + 10MP Tele 3x + 12MP Siêu rộng; Camera ẩn dưới màn hình 4MP + Ngoài 10MP",
                    Battery = "4.400 mAh, Sạc nhanh 25W, Sạc không dây Fast Wireless 2.0",
                    Color = "Xanh Navy (Navy Blue)",
                    IsFeatured = true,
                    IsNew = true,
                    IsActive = true
                },
                new Product
                {
                    Name = "Xiaomi 14 Ultra 16GB/512GB",
                    Slug = "xiaomi-14-ultra-512gb",
                    SKU = "XIA-14U-512",
                    CategoryId = catPhone,
                    BrandId = brandXiaomi,
                    OriginalPrice = 32990000,
                    SalePrice = 29990000,
                    CostPrice = 26500000,
                    StockQuantity = 25,
                    WarrantyMonths = 18,
                    ImageUrl = "/images/products/xiaomi-14-ultra.jpg",
                    ShortDescription = "Kiệt tác nhiếp ảnh ống kính quang học Leica Summilux thế hệ mới, cảm biến 1 inch LYT-900.",
                    FullDescription = "Xiaomi 14 Ultra mang đến cụm 4 camera 50MP tinh chỉnh bởi huyền thoại Leica, cảm biến chính 1 inch LYT-900 có khẩu độ vô cấp f/1.63 - f/4.0. Khung hợp kim nhôm 6M42 nguyên khối siêu cứng vững, màn hình Liquid Display cong nhẹ 4 cạnh tuyệt mỹ.",
                    Screen = "6.73 inch LTPO AMOLED, 120Hz, 3000 nits, Dolby Vision & HDR10+",
                    CPU = "Qualcomm Snapdragon 8 Gen 3 (4nm)",
                    RAM = "16GB LPDDR5X",
                    Storage = "512GB UFS 4.0",
                    Camera = "4 camera 50MP Leica: Cảm biến chính 1 inch biến thiên + Tele 75mm OIS + Periscope 120mm + UltraWide 122°",
                    Battery = "5.000 mAh, Sạc siêu nhanh có dây HyperCharge 90W (33 phút đầy) & Không dây 80W",
                    Color = "Đen Da Sinh Học (Black Vegan Leather)",
                    IsFeatured = true,
                    IsNew = true,
                    IsActive = true
                },
                new Product
                {
                    Name = "OPPO Find X7 Ultra 16GB/512GB",
                    Slug = "oppo-find-x7-ultra-512gb",
                    SKU = "OPP-FX7U-512",
                    CategoryId = catPhone,
                    BrandId = brandOppo,
                    OriginalPrice = 27990000,
                    SalePrice = 25490000,
                    CostPrice = 22800000,
                    StockQuantity = 18,
                    WarrantyMonths = 12,
                    ImageUrl = "/images/products/oppo-find-x8.jpg",
                    ShortDescription = "Điện thoại đầu tiên trên thế giới trang bị hệ thống Dual Periscope Telephoto liên kết cùng Hasselblad.",
                    FullDescription = "OPPO Find X7 Ultra thiết lập chuẩn mực mới cho nhiếp ảnh di động với cụm camera kép tiềm vọng zoom quang 3x và 6x, cảm biến Sony LYT-900 1-inch thế hệ thứ hai. Công nghệ sạc nhanh 100W SuperVOOC sạc đầy pin trong tích tắc.",
                    Screen = "6.82 inch LTPO AMOLED 2K, 120Hz, 4500 nits đỉnh sáng",
                    CPU = "Snapdragon 8 Gen 3 (4nm)",
                    RAM = "16GB",
                    Storage = "512GB",
                    Camera = "Chính 50MP 1-inch + Tiềm vọng 50MP 3x + Tiềm vọng 50MP 6x + Góc rộng 50MP Hasselblad",
                    Battery = "5.000 mAh, SuperVOOC 100W, Sạc không dây AirVOOC 50W",
                    Color = "Nâu Bò Cổ Điển (Sepia Brown)",
                    IsFeatured = false,
                    IsNew = true,
                    IsActive = true
                },
                new Product
                {
                    Name = "MacBook Pro 14 inch M3 Pro 18GB/512GB",
                    Slug = "macbook-pro-14-m3-pro-512gb",
                    SKU = "APL-MBP14-M3P",
                    CategoryId = catLaptop,
                    BrandId = brandApple,
                    OriginalPrice = 49990000,
                    SalePrice = 47490000,
                    CostPrice = 43000000,
                    StockQuantity = 15,
                    WarrantyMonths = 12,
                    ImageUrl = "/images/products/macbook-pro-14.jpg",
                    ShortDescription = "Hiệu năng đột phá với chip M3 Pro kiến trúc 3nm, màu Đen Không Gian (Space Black) quyền lực.",
                    FullDescription = "MacBook Pro 14 inch mang đến sức mạnh đồ họa vượt bậc cho lập trình viên, dựng phim 8K và kỹ sư dữ liệu. Màn hình Liquid Retina XDR độ sáng liên tục 1000 nits, thời lượng pin ấn tượng lên đến 18 giờ làm việc liên tục.",
                    Screen = "14.2 inch Liquid Retina XDR (3024x1964), 120Hz ProMotion, 1600 nits đỉnh HDR",
                    CPU = "Apple M3 Pro (11-core CPU, 14-core GPU, 16-core Neural Engine)",
                    RAM = "18GB Unified Memory",
                    Storage = "512GB SSD siêu tốc",
                    Camera = "1080p FaceTime HD Camera với xử lý hình ảnh điện toán",
                    Battery = "72.4 Wh Li-Po, Sạc MagSafe 3 70W, thời lượng pin 18 giờ",
                    Color = "Đen Không Gian (Space Black)",
                    IsFeatured = true,
                    IsNew = false,
                    IsActive = true
                },
                new Product
                {
                    Name = "ASUS ROG Zephyrus G16 OLED Gaming",
                    Slug = "asus-rog-zephyrus-g16-oled",
                    SKU = "ASU-G16-RTX4070",
                    CategoryId = catLaptop,
                    BrandId = brandAsus,
                    OriginalPrice = 54990000,
                    SalePrice = 51990000,
                    CostPrice = 46500000,
                    StockQuantity = 12,
                    WarrantyMonths = 24,
                    ImageUrl = "/images/products/asus-rog-g16.jpg",
                    ShortDescription = "Laptop gaming mỏng nhẹ chuẩn doanh nhân với màn hình ROG Nebula OLED 240Hz và đồ họa RTX 4070.",
                    FullDescription = "Zephyrus G16 2024 sở hữu thân máy nhôm CNC nguyên khối siêu mỏng 1.49cm. Bộ xử lý Intel Core Ultra 9 tích hợp NPU AI cùng card đồ họa NVIDIA GeForce RTX 4070 8GB GDDR6 sẵn sàng chinh phục mọi tựa game AAA và ứng dụng sáng tạo 3D nặng.",
                    Screen = "16.0 inch 2.5K (2560x1600) ROG Nebula OLED, 240Hz/0.2ms, 100% DCI-P3, G-SYNC",
                    CPU = "Intel Core Ultra 9 185H (16 nhân, 22 luồng, xung nhịp lên đến 5.1GHz)",
                    RAM = "32GB LPDDR5X 7467MHz",
                    Storage = "1TB PCIe 4.0 NVMe M.2 SSD",
                    Camera = "1080p FHD IR Camera hỗ trợ mở khóa khuôn mặt Windows Hello",
                    Battery = "90WHrs 4-cell Li-ion, Sạc nhanh 240W",
                    Color = "Xám Eclipse Gray",
                    IsFeatured = false,
                    IsNew = true,
                    IsActive = true
                },
                new Product
                {
                    Name = "iPad Pro 11 inch M4 Wi-Fi 256GB",
                    Slug = "ipad-pro-11-m4-256gb",
                    SKU = "APL-IPADP11-M4",
                    CategoryId = catTablet,
                    BrandId = brandApple,
                    OriginalPrice = 28990000,
                    SalePrice = 27490000,
                    CostPrice = 24800000,
                    StockQuantity = 20,
                    WarrantyMonths = 12,
                    ImageUrl = "/images/products/ipad-pro-m4.jpg",
                    ShortDescription = "Thiết kế siêu mỏng chấn động 5.3mm, chip Apple M4 đột phá cùng màn hình Ultra Retina XDR Tandem OLED.",
                    FullDescription = "iPad Pro M4 là thiết bị mỏng nhất Apple từng tạo ra. Công nghệ Tandem OLED hai lớp mang đến độ sáng toàn màn hình 1000 nits và tỷ lệ tương phản 2.000.000:1 cực đỉnh. Tương thích hoàn hảo với Apple Pencil Pro và Magic Keyboard thế hệ mới.",
                    Screen = "11 inch Ultra Retina XDR Tandem OLED, 120Hz ProMotion, True Tone",
                    CPU = "Apple M4 (9-core CPU, 10-core GPU, Ray Tracing phần cứng)",
                    RAM = "8GB",
                    Storage = "256GB",
                    Camera = "Sau 12MP Wide LiDAR Scanner; Trước 12MP Ultra Wide nằm ngang với Center Stage",
                    Battery = "31.29 Wh, Sạc nhanh 20W Type-C Thunderbolt 3 / USB 4",
                    Color = "Bạc Ánh Kim (Silver)",
                    IsFeatured = true,
                    IsNew = true,
                    IsActive = true
                },
                new Product
                {
                    Name = "Apple Watch Ultra 2 GPS + Cellular 49mm",
                    Slug = "apple-watch-ultra-2-49mm",
                    SKU = "APL-AWU2-49",
                    CategoryId = catWatch,
                    BrandId = brandApple,
                    OriginalPrice = 21990000,
                    SalePrice = 19990000,
                    CostPrice = 18000000,
                    StockQuantity = 30,
                    WarrantyMonths = 12,
                    ImageUrl = "/images/products/apple-watch-ultra-2.jpg",
                    ShortDescription = "Đồng hồ thể thao chuyên nghiệp đỉnh cao với vỏ Titanium 49mm, màn hình 3000 nits và GPS tần số kép.",
                    FullDescription = "Chiếc smartwatch bền bỉ và mạnh mẽ nhất cho dân thể thao mạo hiểm, lặn biển và thám hiểm. Chip S9 SiP hỗ trợ thao tác Chạm Hai Lần (Double Tap) kỳ diệu mà không cần chạm tay vào màn hình, còi báo động khẩn cấp 86-decibel vang xa 180 mét.",
                    Screen = "1.92 inch Always-On Retina LTPO OLED, độ sáng siêu khủng 3000 nits, Kính Sapphire phẳng",
                    CPU = "Apple S9 SiP 64-bit lõi kép, chip Ultra Wideband thế hệ thứ hai",
                    RAM = "2GB",
                    Storage = "64GB",
                    Camera = "Không có",
                    Battery = "Pin 542 mAh, sử dụng thông thường 36 giờ, chế độ nguồn điện thấp 72 giờ",
                    Color = "Titanium Tự Nhiên kèm Dây Trail Loop",
                    IsFeatured = false,
                    IsNew = false,
                    IsActive = true
                },
                new Product
                {
                    Name = "Tai nghe Sony WH-1000XM5 Chống Ồn",
                    Slug = "tai-nghe-sony-wh-1000xm5",
                    SKU = "SNY-WH1000XM5-BLK",
                    CategoryId = catAudio,
                    BrandId = brandSony,
                    OriginalPrice = 8490000,
                    SalePrice = 6990000,
                    CostPrice = 5800000,
                    StockQuantity = 40,
                    WarrantyMonths = 12,
                    ImageUrl = "/images/products/sony-wh1000xm5.jpg",
                    ShortDescription = "Đỉnh cao chống ồn chủ động Industry-leading Noise Cancelling với 2 bộ xử lý và 8 micro chuyên dụng.",
                    FullDescription = "Sony WH-1000XM5 thiết lập tiêu chuẩn vàng về trải nghiệm nghe nhạc không gián đoạn. Thiết kế chống ồn không áp lực êm ái, hỗ trợ giải mã âm thanh Hi-Res Audio Wireless qua LDAC và tính năng Speak-to-Chat tự động dừng nhạc khi cất lời nói.",
                    Screen = "Không có",
                    CPU = "Bộ xử lý tích hợp Sony V1 + Bộ xử lý chống ồn chuẩn HD QN1",
                    RAM = "N/A",
                    Storage = "N/A",
                    Camera = "N/A",
                    Battery = "Thời lượng pin 30 giờ khi bật chống ồn (40 giờ khi tắt), Sạc nhanh 3 phút nghe được 3 giờ",
                    Color = "Đen Sang Trọng (Black)",
                    IsFeatured = true,
                    IsNew = false,
                    IsActive = true
                },
                new Product
                {
                    Name = "Loa Bluetooth Marshall Stanmore III 80W",
                    Slug = "loa-bluetooth-marshall-stanmore-iii",
                    SKU = "MSH-STANMORE3-BRN",
                    CategoryId = catAudio,
                    BrandId = brandMarshall,
                    OriginalPrice = 10490000,
                    SalePrice = 8990000,
                    CostPrice = 7500000,
                    StockQuantity = 20,
                    WarrantyMonths = 12,
                    ImageUrl = "/images/products/marshall-emberton-2.jpg",
                    ShortDescription = "Âm thanh trường rộng sống động tràn ngập không gian phòng với công suất 80W RMS và kết nối Bluetooth 5.2.",
                    FullDescription = "Stanmore III là biểu tượng của âm thanh Rock quý tộc đến từ vương quốc Anh. Thiết kế bọc da cổ điển, màng ê-căng sọc vàng đặc trưng và nút xoay cơ học bằng đồng thau tinh xảo. Hỗ trợ kết nối cổng AUX 3.5mm và RCA truyền thống.",
                    Screen = "Không có",
                    CPU = "Bộ khuếch đại Class D: 1 loa woofer 50W + 2 loa tweeter 15W",
                    RAM = "N/A",
                    Storage = "N/A",
                    Camera = "N/A",
                    Battery = "Cắm nguồn điện trực tiếp AC 100-240V, không tích hợp pin",
                    Color = "Nâu Vintage (Brown)",
                    IsFeatured = false,
                    IsNew = false,
                    IsActive = true
                },
                new Product
                {
                    Name = "Củ sạc Anker Prime 67W GaN 3 Cổng (2C1A)",
                    Slug = "cu-sac-anker-prime-67w-gan",
                    SKU = "ANK-A2669-BLK",
                    CategoryId = catAccessory,
                    BrandId = brandAnker,
                    OriginalPrice = 1290000,
                    SalePrice = 990000,
                    CostPrice = 650000,
                    StockQuantity = 100,
                    WarrantyMonths = 18,
                    ImageUrl = "/images/products/anker-ganprime-65w.jpg",
                    ShortDescription = "Công nghệ GaNPrime độc quyền nhỏ hơn 51% so với củ sạc 67W truyền thống, sạc đồng thời 3 thiết bị.",
                    FullDescription = "Củ sạc thông minh Anker Prime 67W trang bị công nghệ phân phối dòng điện động PowerIQ 4.0 và cảm biến kiểm soát nhiệt độ ActiveShield 2.0 đo nhiệt độ 3 triệu lần mỗi ngày để bảo vệ tối đa điện thoại và laptop của bạn.",
                    Screen = "Không có",
                    CPU = "Chip GaN thế hệ mới tích hợp công nghệ bảo vệ ActiveShield 2.0",
                    RAM = "N/A",
                    Storage = "N/A",
                    Camera = "N/A",
                    Battery = "N/A (Cắm nguồn AC trực tiếp)",
                    Color = "Đen Vân Kim Loại",
                    IsFeatured = false,
                    IsNew = true,
                    IsActive = true
                }
            };
            await context.Products.AddRangeAsync(products);
            await context.SaveChangesAsync();

            // 7. SEED CHI NHÁNH SHOWROOM & TRUNG TÂM BẢO HÀNH TECHCARE
            var branches = new List<RepairBranch>
            {
                new RepairBranch
                {
                    Name = "Trung tâm Bảo hành & Sửa chữa TechCare Hoàng Văn Thụ",
                    Address = "Số 126 Hoàng Văn Thụ, TP. Thái Nguyên",
                    Hotline = "0208.3855.888",
                    OpeningHours = "08:00 - 21:30 (Thứ 2 - CN)",
                    IsActive = true
                },
                new RepairBranch
                {
                    Name = "Chi nhánh Kỹ thuật TechCare Lương Ngọc Quyến",
                    Address = "Số 48 Lương Ngọc Quyến, TP. Thái Nguyên",
                    Hotline = "0208.3855.999",
                    OpeningHours = "08:00 - 21:30 (Thứ 2 - CN)",
                    IsActive = true
                },
                new RepairBranch
                {
                    Name = "Trung tâm Tiếp nhận & Ép kính TechCare Gang Thép",
                    Address = "Số 234 Cách Mạng Tháng 8, TP. Thái Nguyên",
                    Hotline = "0208.3855.666",
                    OpeningHours = "08:00 - 21:00 (Thứ 2 - CN)",
                    IsActive = true
                }
            };
            await context.RepairBranches.AddRangeAsync(branches);
            await context.SaveChangesAsync();

            // 8. SEED BẢNG GIÁ DỊCH VỤ SỬA CHỮA LINH KIỆN TECHCARE
            var repairServices = new List<RepairService>
            {
                new RepairService { ServiceName = "Thay Màn hình iPhone 15 / 16 Series Chính Hãng", DeviceType = "Điện thoại Apple iPhone", EstimatedCost = 4500000, EstimatedTime = "60 - 90 phút (Lấy ngay)", WarrantyPeriod = "12 tháng đổi mới", IsActive = true },
                new RepairService { ServiceName = "Thay Pin Chuẩn Dung Lượng Cao / Pin Pisen", DeviceType = "Điện thoại iPhone / Android", EstimatedCost = 650000, EstimatedTime = "30 - 45 phút", WarrantyPeriod = "12 tháng bảo hành cháy nổ", IsActive = true },
                new RepairService { ServiceName = "Ép Kính Cảm Ứng Màn Hình Cong Samsung Galaxy", DeviceType = "Samsung Galaxy S / Note / Z Fold", EstimatedCost = 1200000, EstimatedTime = "90 - 120 phút", WarrantyPeriod = "6 tháng bọt keo", IsActive = true },
                new RepairService { ServiceName = "Sửa Chữa / Cứu Cáp Màn Hình Cổ Cáp Màn Gập", DeviceType = "Samsung Z Flip / Z Fold", EstimatedCost = 1800000, EstimatedTime = "120 - 180 phút", WarrantyPeriod = "6 tháng", IsActive = true },
                new RepairService { ServiceName = "Thay Cụm Cáp Sạc & Micro Đàm Thoại", DeviceType = "Điện thoại thông minh mọi dòng", EstimatedCost = 450000, EstimatedTime = "30 - 60 phút", WarrantyPeriod = "6 tháng", IsActive = true },
                new RepairService { ServiceName = "Vệ Sinh Máy & Tra Keo Tản Nhiệt Laptop / Phone", DeviceType = "Laptop & Smartphone", EstimatedCost = 150000, EstimatedTime = "20 - 30 phút", WarrantyPeriod = "Kiểm tra miễn phí", IsActive = true }
            };
            await context.RepairServices.AddRangeAsync(repairServices);
            await context.SaveChangesAsync();

            // 9. SEED MÃ KHUYẾN MẠI (DISCOUNTS & VOUCHERS)
            var discounts = new List<Discount>
            {
                new Discount
                {
                    Code = "TECHCARE500",
                    Description = "Giảm ngay 500.000 ₫ cho đơn hàng công nghệ từ 15 triệu",
                    DiscountType = "FixedAmount",
                    DiscountValue = 500000,
                    MinOrderAmount = 15000000,
                    MaxDiscountAmount = 500000,
                    StartDate = DateTime.UtcNow.AddMonths(-1),
                    EndDate = DateTime.UtcNow.AddYears(1),
                    UsageLimit = 200,
                    UsedCount = 14,
                    IsActive = true
                },
                new Discount
                {
                    Code = "GIAM100K",
                    Description = "Giảm 100.000 ₫ cho phụ kiện và đơn hàng từ 2 triệu",
                    DiscountType = "FixedAmount",
                    DiscountValue = 100000,
                    MinOrderAmount = 2000000,
                    MaxDiscountAmount = 100000,
                    StartDate = DateTime.UtcNow.AddMonths(-1),
                    EndDate = DateTime.UtcNow.AddYears(1),
                    UsageLimit = 500,
                    UsedCount = 42,
                    IsActive = true
                },
                new Discount
                {
                    Code = "SUACHUA10",
                    Description = "Giảm 10% phí dịch vụ sửa chữa khi đặt lịch trực tuyến",
                    DiscountType = "Percentage",
                    DiscountValue = 10,
                    MinOrderAmount = 500000,
                    MaxDiscountAmount = 300000,
                    StartDate = DateTime.UtcNow.AddMonths(-1),
                    EndDate = DateTime.UtcNow.AddYears(1),
                    UsageLimit = 300,
                    UsedCount = 18,
                    IsActive = true
                },
                new Discount
                {
                    Code = "WELCOME2026",
                    Description = "Mã chào mừng khách mới giảm 200.000 ₫ đơn từ 5 triệu",
                    DiscountType = "FixedAmount",
                    DiscountValue = 200000,
                    MinOrderAmount = 5000000,
                    MaxDiscountAmount = 200000,
                    StartDate = DateTime.UtcNow.AddMonths(-1),
                    EndDate = DateTime.UtcNow.AddYears(1),
                    UsageLimit = 1000,
                    UsedCount = 65,
                    IsActive = true
                },
                new Discount
                {
                    Code = "SINHVIEN30",
                    Description = "Đặc quyền Thẻ Sinh Viên: Giảm ngay 30% toàn bộ đơn hàng (Áp dụng đồng thời cùng ưu đãi theo ngày)",
                    DiscountType = "Percentage",
                    DiscountValue = 30,
                    MinOrderAmount = 0,
                    MaxDiscountAmount = null,
                    StartDate = DateTime.UtcNow.AddMonths(-1),
                    EndDate = DateTime.UtcNow.AddYears(1),
                    UsageLimit = 1000,
                    UsedCount = 0,
                    IsActive = true
                },
                new Discount
                {
                    Code = "GIAMNGAY",
                    Description = "Ưu đãi theo ngày TechCare: Giảm ngay 10% áp dụng cho mọi khách hàng hôm nay",
                    DiscountType = "Percentage",
                    DiscountValue = 10,
                    MinOrderAmount = 0,
                    MaxDiscountAmount = null,
                    StartDate = DateTime.UtcNow.AddMonths(-1),
                    EndDate = DateTime.UtcNow.AddYears(1),
                    UsageLimit = 1000,
                    UsedCount = 0,
                    IsActive = true
                }
            };
            await context.Discounts.AddRangeAsync(discounts);
            await context.SaveChangesAsync();

            // 10. SEED PHIẾU TIẾP NHẬN SỬA CHỮA MẪU
            var sampleRepair = new RepairRequest
            {
                TicketCode = "SC-20261120-001",
                CustomerName = "Trần Minh Hoàng",
                PhoneNumber = "0912345678",
                DeviceModel = "iPhone 15 Pro Max 256GB Titan Tự Nhiên",
                IMEI = "354928110948215",
                IssueDescription = "Máy bị rơi rạn nứt kính trước góc phải, cảm ứng vẫn vuốt được bình thường, màn hình hiển thị không bị sọc mực.",
                BranchId = branches[0].Id,
                ServiceId = repairServices[0].Id,
                Status = "KiemTra",
                EstimatedCost = 4500000,
                FinalCost = 4500000,
                TechnicianNotes = "Đã nhận máy vào 09:30. Kỹ thuật viên kiểm tra phần cứng: Màn trong còn hiển thị 100%, faceID hoạt động bình thường, đang chuẩn bị thay kính chính hãng.",
                CreatedAt = DateTime.UtcNow.AddHours(-3),
                ExpectedReturnDate = DateTime.UtcNow.AddHours(2)
            };
            await context.RepairRequests.AddAsync(sampleRepair);
            await context.SaveChangesAsync();
            }

            // Bổ sung tài khoản nhân viên, sinh viên, sản phẩm TGDĐ & dữ liệu 360° / hiệu năng
            await EnsureExtraSeedDataAsync(context);
        }

        private static async Task EnsureSchemaUpToDateAsync(QLDTContext context)
        {
            var sqlStatements = new[]
            {
                "IF COL_LENGTH('Products', 'Gallery360Images') IS NULL ALTER TABLE Products ADD Gallery360Images NVARCHAR(MAX) NULL;",
                "IF COL_LENGTH('Products', 'AnatomyImageUrl') IS NULL ALTER TABLE Products ADD AnatomyImageUrl NVARCHAR(1000) NULL;",
                "IF COL_LENGTH('Products', 'Dimensions') IS NULL ALTER TABLE Products ADD Dimensions NVARCHAR(200) NULL;",
                "IF COL_LENGTH('Products', 'PerformanceSpecs') IS NULL ALTER TABLE Products ADD PerformanceSpecs NVARCHAR(MAX) NULL;",
                "IF COL_LENGTH('Products', 'SourceUrl') IS NULL ALTER TABLE Products ADD SourceUrl NVARCHAR(500) NULL;",
                "IF COL_LENGTH('Products', 'BundleProductIds') IS NULL ALTER TABLE Products ADD BundleProductIds NVARCHAR(200) NULL;",

                "IF COL_LENGTH('Orders', 'StaffDiscountAmount') IS NULL ALTER TABLE Orders ADD StaffDiscountAmount DECIMAL(18,0) NOT NULL DEFAULT 0;",
                "IF COL_LENGTH('Orders', 'ComboDiscountAmount') IS NULL ALTER TABLE Orders ADD ComboDiscountAmount DECIMAL(18,0) NOT NULL DEFAULT 0;",
                "IF COL_LENGTH('Orders', 'DeliveryType') IS NULL ALTER TABLE Orders ADD DeliveryType NVARCHAR(30) NOT NULL DEFAULT 'HomeDelivery';",
                "IF COL_LENGTH('Orders', 'DistanceKm') IS NULL ALTER TABLE Orders ADD DistanceKm DECIMAL(10,1) NOT NULL DEFAULT 0;",
                "IF COL_LENGTH('Orders', 'ShippingFee') IS NULL ALTER TABLE Orders ADD ShippingFee DECIMAL(18,0) NOT NULL DEFAULT 0;",
                "IF COL_LENGTH('Orders', 'SubTotalAfterDiscount') IS NULL ALTER TABLE Orders ADD SubTotalAfterDiscount DECIMAL(18,0) NOT NULL DEFAULT 0;",
                "IF COL_LENGTH('Orders', 'VatAmount') IS NULL ALTER TABLE Orders ADD VatAmount DECIMAL(18,0) NOT NULL DEFAULT 0;",
                "IF COL_LENGTH('Orders', 'IsLoyaltyClaimed') IS NULL ALTER TABLE Orders ADD IsLoyaltyClaimed BIT NOT NULL DEFAULT 0;",

                "IF COL_LENGTH('OrderDetails', 'OriginalUnitPrice') IS NULL ALTER TABLE OrderDetails ADD OriginalUnitPrice DECIMAL(18,0) NOT NULL DEFAULT 0;",
                "IF COL_LENGTH('OrderDetails', 'DiscountedUnitPrice') IS NULL ALTER TABLE OrderDetails ADD DiscountedUnitPrice DECIMAL(18,0) NOT NULL DEFAULT 0;",
                "IF COL_LENGTH('OrderDetails', 'UnitDiscountAmount') IS NULL ALTER TABLE OrderDetails ADD UnitDiscountAmount DECIMAL(18,0) NOT NULL DEFAULT 0;",
                "IF COL_LENGTH('OrderDetails', 'IsComboItem') IS NULL ALTER TABLE OrderDetails ADD IsComboItem BIT NOT NULL DEFAULT 0;",
                "IF COL_LENGTH('OrderDetails', 'WarrantyMonths') IS NULL ALTER TABLE OrderDetails ADD WarrantyMonths INT NOT NULL DEFAULT 12;",
                "IF COL_LENGTH('OrderDetails', 'WarrantyCode') IS NULL ALTER TABLE OrderDetails ADD WarrantyCode NVARCHAR(50) NULL;",

                "IF COL_LENGTH('RepairRequests', 'ServiceDeliveryType') IS NULL ALTER TABLE RepairRequests ADD ServiceDeliveryType NVARCHAR(30) NOT NULL DEFAULT 'AtBranch';",
                "IF COL_LENGTH('RepairRequests', 'PickupAddress') IS NULL ALTER TABLE RepairRequests ADD PickupAddress NVARCHAR(300) NULL;",
                "IF COL_LENGTH('RepairRequests', 'DistanceKm') IS NULL ALTER TABLE RepairRequests ADD DistanceKm DECIMAL(10,1) NOT NULL DEFAULT 0;",
                "IF COL_LENGTH('RepairRequests', 'PickupFee') IS NULL ALTER TABLE RepairRequests ADD PickupFee DECIMAL(18,0) NOT NULL DEFAULT 0;",
                "IF COL_LENGTH('RepairRequests', 'AssignedStaffName') IS NULL ALTER TABLE RepairRequests ADD AssignedStaffName NVARCHAR(100) NULL;",
                "IF COL_LENGTH('RepairServices', 'ApproxPriceRange') IS NULL ALTER TABLE RepairServices ADD ApproxPriceRange NVARCHAR(120) NULL;",

                @"IF OBJECT_ID('ChatMessages', 'U') IS NULL
                  CREATE TABLE ChatMessages (
                      Id INT IDENTITY(1,1) PRIMARY KEY,
                      SessionKey NVARCHAR(80) NOT NULL,
                      CustomerName NVARCHAR(100) NOT NULL,
                      CustomerPhone NVARCHAR(20) NULL,
                      SenderRole NVARCHAR(20) NOT NULL,
                      SenderName NVARCHAR(100) NOT NULL,
                      Message NVARCHAR(1000) NOT NULL,
                      IsReadByStaff BIT NOT NULL DEFAULT 0,
                      CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE()
                  );",
                @"IF OBJECT_ID('DailyGameLogs', 'U') IS NULL
                  CREATE TABLE DailyGameLogs (
                      Id INT IDENTITY(1,1) PRIMARY KEY,
                      SubjectKey NVARCHAR(80) NOT NULL,
                      PlayDate DATE NOT NULL,
                      WheelSpinsUsed INT NOT NULL DEFAULT 0,
                      BonusSpinsAllowed INT NOT NULL DEFAULT 0,
                      DailyGameCoinsEarned INT NOT NULL DEFAULT 0
                  );",
                @"IF OBJECT_ID('ChatSessions', 'U') IS NULL
                  CREATE TABLE ChatSessions (
                      Id INT IDENTITY(1,1) PRIMARY KEY,
                      SessionKey NVARCHAR(80) NOT NULL,
                      CustomerName NVARCHAR(100) NOT NULL,
                      CustomerPhone NVARCHAR(20) NULL,
                      StartedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
                      ExpiresAt DATETIME2 NOT NULL,
                      IsClosed BIT NOT NULL DEFAULT 0
                  );"
            };

            foreach (var sql in sqlStatements)
            {
                await context.Database.ExecuteSqlRawAsync(sql);
            }
        }

        private static async Task EnsureExtraSeedDataAsync(QLDTContext context)
        {
            // 1. Đảm bảo đầy đủ tài khoản Nhân viên & Sinh viên
            var extraUsers = new List<User>
            {
                new User
                {
                    Username = "nhanvien2",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("Staff@123"),
                    FullName = "Phạm Quốc Bảo (NV Xác Thực & Giao Nhận)",
                    Email = "bao.pq@techcare.vn",
                    PhoneNumber = "0966666666",
                    Role = "Staff",
                    Department = "Giao nhận & Xác thực đơn",
                    IsActive = true
                },
                new User
                {
                    Username = "kythuat",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("Staff@123"),
                    FullName = "Lê Văn Đức (Kỹ Thuật Viên Tận Nhà)",
                    Email = "duc.lv@techcare.vn",
                    PhoneNumber = "0955555555",
                    Role = "Staff",
                    Department = "Kỹ thuật sửa chữa",
                    IsActive = true
                },
                new User
                {
                    Username = "sinhvien",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("SinhVien@123"),
                    FullName = "Nguyễn Hoàng Nam (Sinh Viên CNTT)",
                    Email = "nam.nh@tnut.edu.vn",
                    PhoneNumber = "0934567890",
                    Role = "Customer",
                    Department = "Sinh viên đối tác (-30%)",
                    IsActive = true
                }
            };

            foreach (var u in extraUsers)
            {
                if (!await context.Users.AnyAsync(x => x.Username == u.Username))
                {
                    await context.Users.AddAsync(u);
                }
            }
            await context.SaveChangesAsync();

            // 2. Seed Samsung Galaxy A57 5G (cào từ TGDĐ) & Phụ kiện mua kèm nếu chưa có
            var catPhone = await context.Categories.FirstOrDefaultAsync(c => c.Slug == "dien-thoai-thong-minh");
            var catAcc = await context.Categories.FirstOrDefaultAsync(c => c.Slug == "phu-kien-cao-cap");
            var brandSamsung = await context.Brands.FirstOrDefaultAsync(b => b.Name == "Samsung");

            if (catPhone != null && catAcc != null && brandSamsung != null)
            {
                var accProducts = new List<Product>
                {
                    new Product
                    {
                        Name = "Ốp lưng Galaxy A57 PC Samsung Chính Hãng",
                        Slug = "op-lung-galaxy-a57-pc-samsung",
                        SKU = "SAM-CASE-A57-PC",
                        CategoryId = catAcc.Id,
                        BrandId = brandSamsung.Id,
                        OriginalPrice = 390000,
                        SalePrice = 195000,
                        CostPrice = 120000,
                        StockQuantity = 80,
                        WarrantyMonths = 3,
                        ImageUrl = "/images/products/placeholder-phone.svg",
                        ShortDescription = "Ốp lưng trong suốt chính hãng Samsung bảo vệ chống sốc tối ưu cho Galaxy A57 5G.",
                        FullDescription = "Ốp lưng Polycarbonate cao cấp chính hãng Samsung thiết kế ôm khít thân máy mỏng 6.9mm, chống ố vàng và bảo vệ cụm 3 camera sau.",
                        Dimensions = "163.2 x 78.5 x 8.8 mm | 24g",
                        PerformanceSpecs = "Chất liệu: Nhựa cứng PC chống trầy|Tương thích: Galaxy A57 5G|Bảo vệ: Chống sốc 4 góc, viền camera nhô cao|Sạc không dây: Hỗ trợ xuyên ốp",
                        Color = "Trong suốt (Clear)",
                        IsActive = true
                    },
                    new Product
                    {
                        Name = "Ốp lưng Galaxy A57 PC TPU AVA+ JC JCS1601",
                        Slug = "op-lung-galaxy-a57-tpu-ava",
                        SKU = "AVA-CASE-A57-TPU",
                        CategoryId = catAcc.Id,
                        BrandId = brandSamsung.Id,
                        OriginalPrice = 150000,
                        SalePrice = 120000,
                        CostPrice = 70000,
                        StockQuantity = 120,
                        WarrantyMonths = 3,
                        ImageUrl = "/images/products/placeholder-phone.svg",
                        ShortDescription = "Ốp lưng dẻo viền TPU chống sốc AVA+ siêu nhẹ, cầm nắm chắc tay.",
                        FullDescription = "Kết hợp mặt lưng PC cứng và viền TPU dẻo giúp tháo lắp dễ dàng, bảo vệ toàn diện các nút âm lượng và nút nguồn.",
                        Dimensions = "163.5 x 78.8 x 9.1 mm | 28g",
                        PerformanceSpecs = "Chất liệu: PC + TPU dẻo|Chống bám vân tay: Có|Độ dày: 1.2mm siêu mỏng|Nút bấm: Phản hồi nhạy",
                        Color = "Trong viền đen",
                        IsActive = true
                    },
                    new Product
                    {
                        Name = "Miếng dán kính cường lực Samsung Galaxy A57 / A17 5G AVA+",
                        Slug = "mieng-dan-kinh-cuong-luc-galaxy-a57",
                        SKU = "AVA-GLASS-A57",
                        CategoryId = catAcc.Id,
                        BrandId = brandSamsung.Id,
                        OriginalPrice = 100000,
                        SalePrice = 80000,
                        CostPrice = 35000,
                        StockQuantity = 150,
                        WarrantyMonths = 1,
                        ImageUrl = "/images/products/placeholder-phone.svg",
                        ShortDescription = "Kính cường lực độ cứng 9H phủ nano hạn chế vân tay, độ trong suốt 99%.",
                        FullDescription = "Kính cường lực vát cạnh 2.5D tương thích màn hình 120Hz và cảm biến vân tay dưới màn hình.",
                        Dimensions = "158.0 x 73.2 x 0.3 mm | 12g",
                        PerformanceSpecs = "Độ cứng: 9H chống trầy xước|Độ truyền sáng: 99.2%|Phủ Nano: Chống nước, chống dầu|Cảm ứng: Tương thích 120Hz",
                        Color = "Trong suốt Full màn",
                        IsActive = true
                    }
                };

                var savedAccIds = new List<int>();
                foreach (var acc in accProducts)
                {
                    var existingAcc = await context.Products.FirstOrDefaultAsync(p => p.SKU == acc.SKU);
                    if (existingAcc == null)
                    {
                        await context.Products.AddAsync(acc);
                        await context.SaveChangesAsync();
                        savedAccIds.Add(acc.Id);
                    }
                    else
                    {
                        savedAccIds.Add(existingAcc.Id);
                    }
                }

                var a57Gallery = System.Text.Json.JsonSerializer.Serialize(new[]
                {
                    "https://cdnv2.tgdd.vn/mwg-static/tgdd/Products/Images/42/363397/samsung-galaxy-a57-5g-xanh-den-1-639104654793386791.jpg",
                    "https://cdnv2.tgdd.vn/mwg-static/tgdd/Products/Images/42/363397/samsung-galaxy-a57-5g-xanh-den-2-639104654801983518.jpg",
                    "https://cdnv2.tgdd.vn/mwg-static/tgdd/Products/Images/42/363397/samsung-galaxy-a57-5g-xanh-den-3-639104654821620691.jpg",
                    "https://cdnv2.tgdd.vn/mwg-static/tgdd/Products/Images/42/363397/samsung-galaxy-a57-5g-xanh-den-4-639104654831598762.jpg",
                    "https://cdnv2.tgdd.vn/mwg-static/tgdd/Products/Images/42/363397/samsung-galaxy-a57-5g-xanh-den-5-639104654840431924.jpg",
                    "https://cdnv2.tgdd.vn/mwg-static/tgdd/Products/Images/42/363397/samsung-galaxy-a57-5g-xanh-den-6-639104654846707929.jpg",
                    "https://cdnv2.tgdd.vn/mwg-static/tgdd/Products/Images/42/363397/samsung-galaxy-a57-5g-xanh-den-7-639104654854411896.jpg",
                    "https://cdnv2.tgdd.vn/mwg-static/tgdd/Products/Images/42/363397/samsung-galaxy-a57-5g-xanh-den-8-639104654862840586.jpg",
                    "https://cdnv2.tgdd.vn/mwg-static/tgdd/Products/Images/42/363397/samsung-galaxy-a57-5g-xanh-den-9-639104654870875138.jpg",
                    "https://cdnv2.tgdd.vn/mwg-static/tgdd/Products/Images/42/363397/samsung-galaxy-a57-5g-xanh-den-10-639104654882571925.jpg",
                    "https://cdnv2.tgdd.vn/mwg-static/tgdd/Products/Images/42/363397/samsung-galaxy-a57-5g-xanh-den-11-639104654891307169.jpg",
                    "https://cdnv2.tgdd.vn/mwg-static/tgdd/Products/Images/42/363397/samsung-galaxy-a57-5g-xanh-den-12-639104654897857610.jpg"
                });

                var a57 = await context.Products.FirstOrDefaultAsync(p => p.SKU == "SAM-A57-5G-256");
                if (a57 == null)
                {
                    a57 = new Product
                    {
                        Name = "Samsung Galaxy A57 5G 8GB/256GB",
                        Slug = "samsung-galaxy-a57-8gb-256gb",
                        SKU = "SAM-A57-5G-256",
                        CategoryId = catPhone.Id,
                        BrandId = brandSamsung.Id,
                        OriginalPrice = 16490000,
                        SalePrice = 14990000,
                        CostPrice = 13200000,
                        StockQuantity = 35,
                        WarrantyMonths = 24,
                        ImageUrl = "https://cdnv2.tgdd.vn/pim/cdn/images/202610/samsung-galaxy-a57-5g-xanh-den-thumb220758.jpg",
                        AnatomyImageUrl = "https://cdnv2.tgdd.vn/mwg-static/tgdd/Products/Images/42/363396/Kit/samsung-galaxy-a57-5g-note-639104673181411047.jpg",
                        Gallery360Images = a57Gallery,
                        Dimensions = "161.5 x 76.8 x 6.9 mm | 179g",
                        PerformanceSpecs = "Chipset: Exynos 1680 8 nhân (4nm)|GPU: Xclipse 550 (Kiến trúc RDNA)|Điểm hiệu năng: ~960.000 AnTuTu v10|Màn hình: 120Hz Super AMOLED+ 1900 nits|Kháng nước/bụi: Chuẩn IP68|Kết nối: 5G, Wi-Fi 6E, Bluetooth 5.4, NFC, USB-C|Hệ điều hành: Android 16 (One UI 8.5)",
                        SourceUrl = "https://www.thegioididong.com/dtdd/samsung-galaxy-a57-8gb-256gb",
                        BundleProductIds = string.Join(",", savedAccIds),
                        ShortDescription = "Thiết kế siêu mỏng 6.9mm, khung nhôm Gorilla Glass Victus+, chip Exynos 1680 4nm và màn hình Super AMOLED+ 120Hz.",
                        FullDescription = "Samsung Galaxy A57 5G dữ liệu cào trực tiếp từ Thế Giới Di Động: sở hữu thiết kế siêu mỏng chỉ 6.9mm, kháng nước bụi IP68, chip Exynos 1680 tiến trình 4nm mạnh mẽ cùng GPU Xclipse 550. Cụm 3 camera 50MP OIS + 12MP + 5MP quay 4K sắc nét, pin 5000mAh sạc nhanh 45W.",
                        Screen = "6.7 inch Super AMOLED+, Full HD+, 120Hz, 1900 nits, Gorilla Glass Victus+",
                        CPU = "Exynos 1680 8 nhân (4nm)",
                        RAM = "8GB",
                        Storage = "256GB",
                        Camera = "Chính 50MP OIS + Siêu rộng 12MP + Macro 5MP; Trước 12MP",
                        Battery = "5.000 mAh, Sạc nhanh 45W",
                        Color = "Xanh Đen (Awesome Navy)",
                        IsFeatured = true,
                        IsNew = true,
                        IsActive = true
                    };
                    await context.Products.AddAsync(a57);
                    await context.SaveChangesAsync();
                }
            }

            // 2b. Chuẩn hóa lại ảnh sản phẩm nếu CSDL cũ từng lưu nhầm đường dẫn ảnh theo SKU
            var correctImageBySku = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["SAM-S24U-256"] = "/images/products/samsung-s24-ultra.jpg",
                ["SAM-ZFOLD6-256"] = "/images/products/samsung-zfold6.jpg",
                ["XIA-14U-512"] = "/images/products/xiaomi-14-ultra.jpg",
                ["OPP-FX7U-512"] = "/images/products/oppo-find-x8.jpg",
                ["MSH-STANMORE3-BRN"] = "/images/products/marshall-emberton-2.jpg"
            };
            var skusToFix = correctImageBySku.Keys.ToList();
            var productsToFix = await context.Products.Where(p => skusToFix.Contains(p.SKU)).ToListAsync();
            foreach (var prod in productsToFix)
            {
                if (correctImageBySku.TryGetValue(prod.SKU, out var expectedImg) && prod.ImageUrl != expectedImg)
                {
                    prod.ImageUrl = expectedImg;
                    prod.Gallery360Images = System.Text.Json.JsonSerializer.Serialize(new[] { expectedImg });
                }
            }
            await context.SaveChangesAsync();

            // 2c. Bổ sung thêm các sản phẩm công nghệ sạch đẹp (sử dụng đầy đủ bộ ảnh nội bộ)
            var catWatch = await context.Categories.FirstOrDefaultAsync(c => c.Slug == "dong-ho-thong-minh");
            var catAudio = await context.Categories.FirstOrDefaultAsync(c => c.Slug == "am-thanh-tai-nghe");
            var brandApple = await context.Brands.FirstOrDefaultAsync(b => b.Name == "Apple");
            var brandAnker = await context.Brands.FirstOrDefaultAsync(b => b.Name == "Anker");

            if (catPhone != null && catWatch != null && catAudio != null && catAcc != null && brandApple != null && brandSamsung != null && brandAnker != null)
            {
                var catalogExtras = new List<Product>
                {
                    new Product
                    {
                        Name = "iPhone 16 128GB Chính Hãng VN/A",
                        Slug = "iphone-16-128gb",
                        SKU = "APL-IP16-128",
                        CategoryId = catPhone.Id,
                        BrandId = brandApple.Id,
                        OriginalPrice = 22990000,
                        SalePrice = 21490000,
                        CostPrice = 19200000,
                        StockQuantity = 42,
                        WarrantyMonths = 12,
                        ImageUrl = "/images/products/iphone-16.png",
                        ShortDescription = "Chip Apple A18 3nm mạnh mẽ, Nút Điều Khiển Camera, Nút Tác Vụ và Apple Intelligence.",
                        FullDescription = "iPhone 16 mang đến thiết kế cụm camera dọc mới hỗ trợ quay video không gian, chip A18 hiệu năng vượt trội và thời lượng pin nâng cấp ấn tượng.",
                        Screen = "6.1 inch Super Retina XDR OLED, 2000 nits",
                        CPU = "Apple A18 (3nm)",
                        RAM = "8GB",
                        Storage = "128GB",
                        Camera = "Chính 48MP Fusion + Siêu rộng 12MP; Selfie 12MP",
                        Battery = "3.561 mAh, Sạc nhanh 25W MagSafe",
                        Color = "Xanh Lưu Ly (Ultramarine)",
                        IsFeatured = false,
                        IsNew = true,
                        IsActive = true
                    },
                    new Product
                    {
                        Name = "Tai nghe Apple AirPods Pro 2 (USB-C)",
                        Slug = "apple-airpods-pro-2-usbc",
                        SKU = "APL-APP2-USBC",
                        CategoryId = catAudio.Id,
                        BrandId = brandApple.Id,
                        OriginalPrice = 6190000,
                        SalePrice = 5490000,
                        CostPrice = 4600000,
                        StockQuantity = 55,
                        WarrantyMonths = 12,
                        ImageUrl = "/images/products/airpods-pro-2.jpg",
                        ShortDescription = "Chip H2 chống ồn chủ động gấp 2 lần, Âm thanh thích ứng và hộp sạc MagSafe USB-C.",
                        FullDescription = "AirPods Pro thế hệ thứ 2 với cổng USB-C hỗ trợ Lossless Audio khi kết nối Vision Pro, kháng bụi nước IP54 cho cả tai nghe và hộp sạc.",
                        Screen = "Không có",
                        CPU = "Chip Apple H2 + U1 trên hộp sạc",
                        RAM = "N/A",
                        Storage = "N/A",
                        Camera = "N/A",
                        Battery = "6 giờ nghe liên tục (30 giờ kèm hộp sạc)",
                        Color = "Trắng (White)",
                        IsFeatured = true,
                        IsNew = true,
                        IsActive = true
                    },
                    new Product
                    {
                        Name = "Samsung Galaxy Watch 7 Bluetooth 44mm",
                        Slug = "samsung-galaxy-watch-7-44mm",
                        SKU = "SAM-GW7-44",
                        CategoryId = catWatch.Id,
                        BrandId = brandSamsung.Id,
                        OriginalPrice = 8490000,
                        SalePrice = 7290000,
                        CostPrice = 6100000,
                        StockQuantity = 28,
                        WarrantyMonths = 12,
                        ImageUrl = "/images/products/galaxy-watch-7.svg",
                        ShortDescription = "Chip Exynos W1000 3nm đầu tiên, cảm biến BioActive thế hệ mới & Galaxy AI theo dõi sức khỏe.",
                        FullDescription = "Galaxy Watch 7 sở hữu GPS tần số kép chính xác cao, phân tích chỉ số năng lượng Energy Score bằng AI và kính Sapphire chống trầy.",
                        Screen = "1.5 inch Super AMOLED, Kính Sapphire",
                        CPU = "Exynos W1000 5 nhân (3nm)",
                        RAM = "2GB",
                        Storage = "32GB",
                        Camera = "Không có",
                        Battery = "425 mAh, Sạc nhanh không dây",
                        Color = "Xanh Rêu (Green)",
                        IsFeatured = false,
                        IsNew = true,
                        IsActive = true
                    },
                    new Product
                    {
                        Name = "Chuột không dây Logitech MX Master 3S",
                        Slug = "chuot-logitech-mx-master-3s",
                        SKU = "LOG-MXM3S-GRY",
                        CategoryId = catAcc.Id,
                        BrandId = brandAnker.Id,
                        OriginalPrice = 2490000,
                        SalePrice = 2190000,
                        CostPrice = 1750000,
                        StockQuantity = 36,
                        WarrantyMonths = 12,
                        ImageUrl = "/images/products/logitech-mx-master-3s.jpg",
                        ShortDescription = "Con lăn điện từ MagSpeed siêu êm, cảm biến 8000 DPI chạy trên mọi bề mặt kể cả kính.",
                        FullDescription = "Logitech MX Master 3S thiết kế công thái học chuẩn mực cho lập trình viên và designer, kết nối cùng lúc 3 thiết bị qua Bluetooth hoặc Logi Bolt.",
                        Screen = "Không có",
                        CPU = "Cảm biến Darkfield 8000 DPI",
                        RAM = "N/A",
                        Storage = "N/A",
                        Camera = "N/A",
                        Battery = "500 mAh, dùng 70 ngày, sạc nhanh USB-C",
                        Color = "Xám Graphite",
                        IsFeatured = false,
                        IsNew = false,
                        IsActive = true
                    }
                };

                foreach (var item in catalogExtras)
                {
                    if (!await context.Products.AnyAsync(p => p.SKU == item.SKU))
                    {
                        await context.Products.AddAsync(item);
                    }
                }
                await context.SaveChangesAsync();
            }

            // 3. Làm giàu thông số hiệu năng chi tiết & dữ liệu xoay 360° cho TẤT CẢ sản phẩm (điện thoại, máy tính, tablet, đồng hồ, tai nghe, loa, phụ kiện)
            var allProducts = await context.Products.Include(p => p.Category).ToListAsync();
            foreach (var p in allProducts)
            {
                bool changed = false;
                var catSlug = p.Category?.Slug ?? "";

                if (string.IsNullOrWhiteSpace(p.Dimensions))
                {
                    p.Dimensions = catSlug switch
                    {
                        "dien-thoai-thong-minh" => p.Name.Contains("Fold") ? "153.5 x 132.6 x 5.6 mm (mở) | 239g" : "162.8 x 77.6 x 8.2 mm | 221g",
                        "laptop-ultrabook" => "312.6 x 221.2 x 15.5 mm | 1.55 kg",
                        "may-tinh-bang" => "249.7 x 177.5 x 5.3 mm | 444g",
                        "dong-ho-thong-minh" => "49.0 x 44.0 x 14.4 mm | 61.4g",
                        "am-thanh-tai-nghe" => p.Name.Contains("Loa") ? "350 x 205 x 188 mm | 4.25 kg" : "220 x 195 x 78 mm | 250g",
                        _ => "72.0 x 54.0 x 33.0 mm | 145g"
                    };
                    changed = true;
                }

                if (string.IsNullOrWhiteSpace(p.PerformanceSpecs))
                {
                    p.PerformanceSpecs = catSlug switch
                    {
                        "dien-thoai-thong-minh" => $"Chip xử lý: {p.CPU ?? "Flagship SoC"}|Đồ họa GPU: Ray Tracing phần cứng thế hệ mới|Tần số quét: 120Hz Adaptive ProMotion|Tốc độ sạc: Sạc nhanh & không dây từ tính|Kháng nước/bụi: IP68 chuẩn flagship|Kết nối: 5G, Wi-Fi 7, Bluetooth 5.4, NFC",
                        "laptop-ultrabook" => $"Vi xử lý: {p.CPU ?? "Hiệu năng cao"}|Tản nhiệt: Quạt kép buồng hơi siêu êm|Màn hình chuẩn màu: 100% DCI-P3, 120Hz+|Cổng kết nối: Thunderbolt 4, HDMI 2.1, Wi-Fi 6E|Thời lượng pin: Lên đến 14 - 18 giờ|Âm thanh: 6 loa Spatial Audio Dolby Atmos",
                        "may-tinh-bang" => $"Vi xử lý: {p.CPU ?? "Apple M-Series"}|Đồ họa: GPU 10 nhân chuyên dựng hình 3D|Màn hình: OLED 120Hz độ tương phản 2.000.000:1|Bút cảm ứng: Hỗ trợ độ trễ 9ms|Cổng truyền tải: USB 4 / Thunderbolt 40Gbps|Kết nối: Wi-Fi 6E & Bluetooth 5.3",
                        "dong-ho-thong-minh" => $"Vi xử lý: {p.CPU ?? "SiP Dual-Core"}|Cảm biến: Điện tâm đồ ECG, SpO2, Nhịp tim quang học|Độ bền: Vỏ Titan + Kính Sapphire, chống nước 100m|Định vị: GPS băng tần kép L1 + L5 chính xác cao|Pin: 36 - 72 giờ hoạt động liên tục",
                        "am-thanh-tai-nghe" => p.Name.Contains("Loa")
                            ? "Công suất RMS: 80W Class D (1 Woofer 50W + 2 Tweeter 15W)|Dải tần đáp ứng: 45Hz - 20.000Hz|Áp suất âm thanh: 97 dB @ 1m|Kết nối không dây: Bluetooth 5.2 phạm vi 10m|Cổng có dây: AUX 3.5mm & RCA|Điều chỉnh: Bass / Treble vật lý trực tiếp"
                            : "Driver âm thanh: Màng loa 30mm sợi carbon cao cấp|Chống ồn chủ động (ANC): 8 micro khử ồn -42dB|Codec Hi-Res: LDAC, AAC, SBC (24-bit/96kHz)|Bluetooth: 5.2 đa điểm (2 thiết bị cùng lúc)|Pin & Sạc: 30 giờ ANC, sạc nhanh 3 phút nghe 3 giờ",
                        _ => "Công suất tối đa: 67W GaNPrime PowerIQ 4.0|Số cổng sạc: 2 USB-C + 1 USB-A|An toàn nhiệt: ActiveShield 2.0 đo nhiệt 3 triệu lần/ngày|Chuẩn bảo vệ: Chống quá áp, đoản mạch toàn diện"
                    };
                    changed = true;
                }

                if (string.IsNullOrWhiteSpace(p.Gallery360Images) && !string.IsNullOrWhiteSpace(p.ImageUrl))
                {
                    // Tạo danh sách khung hình mặc định cho trình xoay 360 độ (tương thích mọi điện thoại, máy tính, tai nghe, loa)
                    p.Gallery360Images = System.Text.Json.JsonSerializer.Serialize(new[] { p.ImageUrl });
                    changed = true;
                }

                if (changed)
                {
                    context.Products.Update(p);
                }
            }
            await context.SaveChangesAsync();

            // 4. Chuẩn hóa Bảng giá Sửa chữa chung cho MỌI thiết bị (Điện thoại, Laptop, Tablet, Tai nghe, Loa, Đồng hồ) kèm giá xấp xỉ
            var existingServices = await context.RepairServices.ToListAsync();
            if (existingServices.Any(s => string.IsNullOrEmpty(s.ApproxPriceRange)))
            {
                var universalPresets = new[]
                {
                    new { Name = "Vệ sinh, sấy khô chống nước & Tra keo tản nhiệt", Cat = "Mọi thiết bị (Phone, Laptop, Loa, Tai nghe)", Price = 200000m, Range = "~ 150.000 - 350.000 ₫", Time = "20 - 40 phút", Warranty = 3 },
                    new { Name = "Thay chân sạc Type-C / Lightning / Jack âm thanh / Nút bấm", Cat = "Điện thoại, Tablet, Laptop, Tai nghe, Loa", Price = 350000m, Range = "~ 250.000 - 550.000 ₫", Time = "30 - 60 phút", Warranty = 6 },
                    new { Name = "Thay Pin chính hãng dung lượng chuẩn / cao", Cat = "Mọi dòng Điện thoại, Tablet, Laptop, Đồng hồ, Loa", Price = 550000m, Range = "~ 350.000 - 1.250.000 ₫", Time = "30 - 60 phút", Warranty = 12 },
                    new { Name = "Sửa Loa / Micro / Màng loa / Khử rè âm thanh", Cat = "Điện thoại, Laptop, Tai nghe, Loa Bluetooth", Price = 450000m, Range = "~ 300.000 - 950.000 ₫", Time = "45 - 90 phút", Warranty = 6 },
                    new { Name = "Ép kính cảm ứng / Thay mặt kính bảo vệ", Cat = "Mọi dòng Smartphone, Tablet, Đồng hồ thông minh", Price = 750000m, Range = "~ 450.000 - 1.500.000 ₫", Time = "60 - 120 phút", Warranty = 6 },
                    new { Name = "Sửa chữa Mainboard / Mất nguồn / Nâng cấp RAM, SSD", Cat = "Điện thoại, Laptop, PC, Thiết bị điện tử", Price = 850000m, Range = "~ 500.000 - 2.200.000 ₫", Time = "90 - 180 phút", Warranty = 6 },
                    new { Name = "Thay Cụm Camera / Cảm biến / Chống rung OIS", Cat = "Mọi dòng Điện thoại & Tablet", Price = 950000m, Range = "~ 600.000 - 1.800.000 ₫", Time = "60 - 90 phút", Warranty = 6 },
                    new { Name = "Thay Màn hình hiển thị chính hãng (OLED / AMOLED / IPS)", Cat = "Mọi dòng Điện thoại, Tablet, Laptop", Price = 1800000m, Range = "~ 900.000 - 4.800.000 ₫", Time = "60 - 120 phút", Warranty = 12 }
                };

                for (int i = 0; i < existingServices.Count && i < universalPresets.Length; i++)
                {
                    var svc = existingServices[i];
                    var preset = universalPresets[i];
                    svc.Name = preset.Name;
                    svc.Category = preset.Cat;
                    svc.Price = preset.Price;
                    svc.ApproxPriceRange = preset.Range;
                    svc.ExecutionTime = preset.Time;
                    svc.WarrantyMonths = preset.Warranty;
                    svc.IsActive = true;
                }

                for (int i = existingServices.Count; i < universalPresets.Length; i++)
                {
                    var preset = universalPresets[i];
                    await context.RepairServices.AddAsync(new RepairService
                    {
                        Name = preset.Name,
                        Category = preset.Cat,
                        Price = preset.Price,
                        ApproxPriceRange = preset.Range,
                        ExecutionTime = preset.Time,
                        WarrantyMonths = preset.Warranty,
                        IsActive = true
                    });
                }

                await context.SaveChangesAsync();
            }
        }
    }
}
