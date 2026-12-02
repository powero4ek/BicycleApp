-- База данных ООО «ВелосипедДрайв» (магазин велосипедов)
-- СУБД: SQLite 3. Схема в 3НФ. Именование: snake_case, <таблица>_id для ключей.
PRAGMA foreign_keys = ON;

DROP TABLE IF EXISTS order_item;
DROP TABLE IF EXISTS customer_order;
DROP TABLE IF EXISTS product;
DROP TABLE IF EXISTS app_user;
DROP TABLE IF EXISTS pickup_point;
DROP TABLE IF EXISTS order_status;
DROP TABLE IF EXISTS unit;
DROP TABLE IF EXISTS supplier;
DROP TABLE IF EXISTS manufacturer;
DROP TABLE IF EXISTS category;
DROP TABLE IF EXISTS role;

CREATE TABLE role (
    role_id   INTEGER PRIMARY KEY AUTOINCREMENT,
    role_name TEXT NOT NULL UNIQUE
);

CREATE TABLE app_user (
    user_id       INTEGER PRIMARY KEY AUTOINCREMENT,
    role_id       INTEGER NOT NULL REFERENCES role (role_id),
    full_name     TEXT NOT NULL,
    login         TEXT NOT NULL UNIQUE,
    password_salt TEXT NOT NULL,
    password_hash TEXT NOT NULL            -- SHA-256(соль + пароль), hex
);

CREATE TABLE category (
    category_id   INTEGER PRIMARY KEY AUTOINCREMENT,
    category_name TEXT NOT NULL UNIQUE
);

CREATE TABLE manufacturer (
    manufacturer_id   INTEGER PRIMARY KEY AUTOINCREMENT,
    manufacturer_name TEXT NOT NULL UNIQUE
);

CREATE TABLE supplier (
    supplier_id   INTEGER PRIMARY KEY AUTOINCREMENT,
    supplier_name TEXT NOT NULL UNIQUE
);

CREATE TABLE unit (
    unit_id   INTEGER PRIMARY KEY AUTOINCREMENT,
    unit_name TEXT NOT NULL UNIQUE
);

CREATE TABLE product (
    product_id       INTEGER PRIMARY KEY AUTOINCREMENT,
    product_article  TEXT    NOT NULL UNIQUE,
    product_name     TEXT    NOT NULL,
    unit_id          INTEGER NOT NULL REFERENCES unit (unit_id),
    product_price    NUMERIC NOT NULL CHECK (product_price >= 0),
    supplier_id      INTEGER NOT NULL REFERENCES supplier (supplier_id),
    manufacturer_id  INTEGER NOT NULL REFERENCES manufacturer (manufacturer_id),
    category_id      INTEGER NOT NULL REFERENCES category (category_id),
    discount_percent INTEGER NOT NULL DEFAULT 0 CHECK (discount_percent BETWEEN 0 AND 100),
    stock_quantity   INTEGER NOT NULL DEFAULT 0 CHECK (stock_quantity >= 0),
    product_description TEXT,
    photo_file_name  TEXT
);

CREATE TABLE pickup_point (
    pickup_point_id      INTEGER PRIMARY KEY AUTOINCREMENT,
    pickup_point_address TEXT NOT NULL UNIQUE
);

CREATE TABLE order_status (
    order_status_id   INTEGER PRIMARY KEY AUTOINCREMENT,
    order_status_name TEXT NOT NULL UNIQUE
);

CREATE TABLE customer_order (
    order_id        INTEGER PRIMARY KEY AUTOINCREMENT,
    order_date      TEXT    NOT NULL,      -- формат yyyy-MM-dd
    delivery_date   TEXT    NOT NULL,      -- формат yyyy-MM-dd
    pickup_point_id INTEGER NOT NULL REFERENCES pickup_point (pickup_point_id),
    user_id         INTEGER NOT NULL REFERENCES app_user (user_id),
    receive_code    TEXT    NOT NULL,
    order_status_id INTEGER NOT NULL REFERENCES order_status (order_status_id),
    CHECK (delivery_date >= order_date)
);

CREATE TABLE order_item (
    order_id   INTEGER NOT NULL REFERENCES customer_order (order_id) ON DELETE CASCADE,
    product_id INTEGER NOT NULL REFERENCES product (product_id),
    quantity   INTEGER NOT NULL CHECK (quantity > 0),
    PRIMARY KEY (order_id, product_id)
);

CREATE INDEX ix_app_user_role_id           ON app_user (role_id);
CREATE INDEX ix_product_category_id        ON product (category_id);
CREATE INDEX ix_product_manufacturer_id    ON product (manufacturer_id);
CREATE INDEX ix_product_supplier_id        ON product (supplier_id);
CREATE INDEX ix_customer_order_user_id     ON customer_order (user_id);
CREATE INDEX ix_customer_order_pickup_id   ON customer_order (pickup_point_id);
CREATE INDEX ix_order_item_product_id      ON order_item (product_id);

-- Импорт данных (данные очищены: пробелы, кириллические «двойники» в артикулах, форматы адресов и дат)

INSERT INTO role (role_id, role_name) VALUES
    (1, 'Администратор'),
    (2, 'Менеджер'),
    (3, 'Авторизированный клиент');

INSERT INTO app_user (user_id, role_id, full_name, login, password_salt, password_hash) VALUES
    (1, 1, 'Никифорова Весения Николаевна', '94d5ous@gmail.com', 'e3034ca2e49e5ccd', 'AC4E025DAF74A5461B7DBC6BC5B9A6DAC7A0E4F782E9EFF55AFD8DCFB233A690'),
    (2, 1, 'Сазонов Руслан Германович', 'uth4iz@mail.com', 'f30015c36ea50724', '1CAAE7597AA4B4ADCF7862049E8C12E410D363F520987797F3953AD1F040F4D9'),
    (3, 1, 'Одинцов Серафим Артёмович', '5d4zbu@tutanota.com', '3ac47cae5f9f03ca', 'A8FD4B45ABF9857BF782208266D3ACC7B9BA11EE0882781C92FC989059E0E35A'),
    (4, 2, 'Ситдикова Елена Анатольевна', 'ptec8ym@yahoo.com', 'c8b029072c567ba3', '70235EF39156C58319A7A6D846338C499995B2C246B1B4DF88F61ACD436A2445'),
    (5, 2, 'Ворсин Петр Евгеньевич', '1qz4kw@mail.com', '84eca9825770d02a', '5AB7C24061C5E16E7326DE3004A3580E62F6E33C2CC5122CBE699B7112519934'),
    (6, 2, 'Старикова Елена Павловна', '4np6se@mail.com', 'afae0ab5643c9f1d', '2432F55F86F0AFA423E62F510776826FFE7F1AF365B0AEC955A94481C5D1DE34'),
    (7, 3, 'Никифорова Анна Семеновна', 'yzls62@outlook.com', '1987acb07784df01', 'ACFF0553F39583A3E18775B0E90E636AE7FD87D75126DB32CE072EB1769DC609'),
    (8, 3, 'Стелина Евгения Петровна', '1diph5e@tutanota.com', '307a83eea828eae8', 'C12EE7F370FD75FC77EBEF553F5F1F3522A15830B20EF396038C907359CA7715'),
    (9, 3, 'Михайлюк Анна Вячеславовна', 'tjde7c@yahoo.com', '9d9b4fc420ab0d80', 'A18A7C4AC72E4F9695E74B8A0624129CCE979BCC847174FDC6C3E10720CB2A81'),
    (10, 3, 'Степанов Михаил Артёмович', 'wpmrc3do@tutanota.com', '5605162f7c386dfe', '493A3E1994EEB726881972F57F1452617A58D0FD5F64EBD89DFBE5A35B158D03');

INSERT INTO category (category_id, category_name) VALUES
    (1, 'Велосипед взрослый горный'),
    (2, 'Велосипед городской подростковый'),
    (3, 'Велосипед городской взрослый'),
    (4, 'Велосипед детский горный'),
    (5, 'Велосипед детский городской');

INSERT INTO manufacturer (manufacturer_id, manufacturer_name) VALUES
    (1, 'Slash'),
    (2, 'Shimano'),
    (3, 'Skill bike'),
    (4, 'NEXT'),
    (5, 'Aero'),
    (6, 'Fizard'),
    (7, 'kari');

INSERT INTO supplier (supplier_id, supplier_name) VALUES
    (1, 'ВелоСтрана'),
    (2, 'ЯндексМаркет'),
    (3, 'Скилс'),
    (4, 'ПерспективаГрупп'),
    (5, 'kari');

INSERT INTO unit (unit_id, unit_name) VALUES
    (1, 'шт.');

INSERT INTO product (product_id, product_article, product_name, unit_id, product_price, supplier_id, manufacturer_id, category_id, discount_percent, stock_quantity, product_description, photo_file_name) VALUES
    (1, 'A112T4', 'Велосипед взрослый горный Slash Stream 27.5 колеса (2025) 17" Черный (162-172 см)', 1, 19775, 1, 1, 1, 30, 15, 'Горный велосипед Slash Stream 27.5 (2025) – легкий и надежный компаньон для поездок по пересеченной местности. Мощные шатуны интенсивно передают усилия мышц на вал каретки.', '1.JPG'),
    (2, 'G843H5', 'Велосипед взрослый горный Slash Stream 27.5 колеса (2025) 19" Синий (172-182 см)', 1, 19791, 1, 1, 1, 30, 9, 'В комплектацию включены дисковые механические тормоза RPT DSC-310. Особый упор разработчики рамы данной модели сделали на увеличение прочности мест наибольшей нагрузки.', '2.JPG'),
    (3, 'D325D4', 'Велосипед городской подростковый серый', 1, 9919, 2, 2, 2, 5, 12, 'Городской подростковый велосипед - идеальный выбор для активного образа жизни!
Откройте для себя комфорт и свободу передвижения с нашим стильным городским велосипедом.', '3.JPG'),
    (4, 'S432T5', 'Велосипед Skill Bike 3051, городской, 21 скорость, сталь, 29" колеса, черно-красный', 1, 16442, 3, 3, 3, 15, 15, 'SKILL BIKE модель 3051 - горный велосипед на спицах, обеспечивающий уверенную и комфортную езду как по городским улицам, так и по горной местности.', '4.JPG'),
    (5, 'F325D4', 'Велосипед Skillbike 3052, горный, складной, рама 17 дюймов, колеса 26 дюймов, 21 скорость', 1, 17985, 3, 3, 1, 18, 50, 'SKILL BIKE модель 3052 - велосипед складной, предназначен для тех, кто ценит комфорт, стиль и максимальную мобильность. Горный велосипед легко помещается в багажник и идеально подходит для активных поездок в городской суете.', '5.JPG'),
    (6, 'G432G6', 'Велосипед Skill Bike 3053, горный, двухподвесный, рама 17 дюймов, колеса 26 дюймов, 21 скорость', 1, 17621, 3, 3, 1, 20, 0, 'SKILL BIKE модель 3053 - горный велосипед на литых дисках, имеет амортизаторы как на переднем, так и на заднем колесе.', '6.JPG'),
    (7, 'H542F5', 'Велосипед MILANO M300, горный, для взрослых, 26", 7 скоростей', 1, 13509, 4, 4, 1, 4, 5, 'Горный велосипед MILANO M300 с диаметром колес 26 дюйма подойдет для подростков и взрослых, без усилий позволит преодолевать любые непроходимые каменистые поверхности и зоны бездорожья.', '7.JPG'),
    (8, 'C346F5', 'Горный велосипед скоростной, колёса 24", рама - 14", черно-красный', 1, 15212, 4, 5, 4, 5, 4, 'Горный велосипед – это надежный и стильный выбор для любителей активного отдыха. Удобное седло из искусственной кожи и наличие подножки добавляют удобства во время поездок.', '8.JPG'),
    (9, 'F256G6', '26" Велосипед Fizard, 15" алюминий, дисковые тормоза, 21 скорость, серый', 1, 15126, 4, 6, 4, 25, 3, 'Горный велосипед Fizard — надёжный универсальный маунтинбайк для города и бездорожья.', '9.JPG'),
    (10, 'J532V5', 'Велосипед двухколесный детский 14 дюймов, со светящимися колесами, черный', 1, 6417, 5, 7, 5, 8, 6, 'Велосипед двухколесный детский 14 дюймов от Kari - это надежный и безопасный транспорт для вашего ребенка.', NULL);

INSERT INTO pickup_point (pickup_point_id, pickup_point_address) VALUES
    (1, '420151, г. Лесной, ул. Вишневая, 32'),
    (2, '125061, г. Лесной, ул. Подгорная, 8'),
    (3, '630370, г. Лесной, ул. Шоссейная, 24'),
    (4, '400562, г. Лесной, ул. Зеленая, 32'),
    (5, '614510, г. Лесной, ул. Маяковского, 47'),
    (6, '410542, г. Лесной, ул. Светлая, 46'),
    (7, '620839, г. Лесной, ул. Цветочная, 8'),
    (8, '443890, г. Лесной, ул. Коммунистическая, 1'),
    (9, '603379, г. Лесной, ул. Спортивная, 46'),
    (10, '603721, г. Лесной, ул. Гоголя, 41'),
    (11, '410172, г. Лесной, ул. Северная, 13'),
    (12, '614611, г. Лесной, ул. Молодежная, 50'),
    (13, '454311, г. Лесной, ул. Новая, 19'),
    (14, '660007, г. Лесной, ул. Октябрьская, 19'),
    (15, '603036, г. Лесной, ул. Садовая, 4'),
    (16, '394060, г. Лесной, ул. Фрунзе, 43'),
    (17, '410661, г. Лесной, ул. Школьная, 50'),
    (18, '625590, г. Лесной, ул. Коммунистическая, 20'),
    (19, '625683, г. Лесной, ул. 8 Марта'),
    (20, '450983, г. Лесной, ул. Комсомольская, 26'),
    (21, '394782, г. Лесной, ул. Чехова, 3'),
    (22, '603002, г. Лесной, ул. Дзержинского, 28'),
    (23, '450558, г. Лесной, ул. Набережная, 30'),
    (24, '344288, г. Лесной, ул. Чехова, 1'),
    (25, '614164, г. Лесной, ул. Степная, 30'),
    (26, '394242, г. Лесной, ул. Коммунистическая, 43'),
    (27, '660540, г. Лесной, ул. Солнечная, 25'),
    (28, '125837, г. Лесной, ул. Шоссейная, 40'),
    (29, '125703, г. Лесной, ул. Партизанская, 49'),
    (30, '625283, г. Лесной, ул. Победы, 46'),
    (31, '614753, г. Лесной, ул. Полевая, 35'),
    (32, '426030, г. Лесной, ул. Маяковского, 44'),
    (33, '450375, г. Лесной, ул. Клубная, 44'),
    (34, '625560, г. Лесной, ул. Некрасова, 12'),
    (35, '630201, г. Лесной, ул. Комсомольская, 17'),
    (36, '190949, г. Лесной, ул. Мичурина, 26');

INSERT INTO order_status (order_status_id, order_status_name) VALUES
    (1, 'Новый'),
    (2, 'Завершен');

INSERT INTO customer_order (order_id, order_date, delivery_date, pickup_point_id, user_id, receive_code, order_status_id) VALUES
    (1, '2023-02-27', '2023-04-20', 1, 10, '901', 1),
    (2, '2022-09-28', '2023-04-21', 11, 1, '902', 1),
    (3, '2023-03-21', '2023-04-22', 2, 2, '903', 1),
    (4, '2023-02-20', '2023-04-23', 11, 3, '904', 2),
    (5, '2023-03-17', '2023-04-24', 2, 10, '905', 2),
    (6, '2023-03-01', '2023-04-25', 15, 1, '906', 2),
    (7, '2023-02-28', '2023-04-26', 3, 2, '907', 2),
    (8, '2023-03-31', '2023-04-27', 19, 3, '908', 1),
    (9, '2023-04-02', '2023-04-28', 5, 10, '909', 1),
    (10, '2023-04-03', '2023-04-29', 19, 10, '910', 1);

INSERT INTO order_item (order_id, product_id, quantity) VALUES
    (1, 1, 2),
    (1, 2, 2),
    (2, 2, 1),
    (2, 1, 1),
    (3, 3, 10),
    (3, 4, 10),
    (4, 5, 5),
    (4, 3, 4),
    (5, 6, 20),
    (5, 7, 20),
    (6, 1, 2),
    (6, 2, 2),
    (7, 8, 3),
    (7, 9, 3),
    (8, 5, 1),
    (8, 6, 1),
    (9, 10, 5),
    (9, 9, 1),
    (10, 9, 5),
    (10, 10, 5);
