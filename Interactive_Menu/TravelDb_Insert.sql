-- Вставка тестовых пользователей
INSERT INTO "TripUser" ("UserId", "TelegramUserId", "TelegramUserName", "RegisteredAt") VALUES
('11111111-1111-1111-1111-111111111111', 123456789, 'user134f', NOW()),
('22222222-2222-2222-2222-222222222222', 987654321, 'user2x34r', NOW());

-- Вставка тестовых поездок
INSERT INTO "TripItem" ("Id", "UserId", "Name", "Comment", "State", "StartedAt", "PlannedDateTime", 
"DepartureLatitude", "DepartureLongitude", "ArrivalLatitude", "ArrivalLongitude", "MaxTravelersCount", "CreatedAt") VALUES
('33333333-3333-3333-3333-333333333333', '11111111-1111-1111-1111-111111111111', 'Москва - Санкт-Петербург', 
'Поездка на выходные', 0, '2024-01-01 00:00:00', '2024-01-15 08:00:00',
55.7558, 37.6176, 59.9343, 30.3351, 3, NOW()),
('44444444-4444-4444-4444-444444444444', '22222222-2222-2222-2222-222222222222', 'За город', 
'Пикник на природе', 1, '2024-01-01 00:00:00', '2024-01-16 10:00:00',
55.7558, 37.6176, 55.4308, 37.5556, 5, NOW());

-- Вставка попутчиков
INSERT INTO "TripItemTravelers" ("TripItemId", "UserId", "JoinedAt") VALUES
('33333333-3333-3333-3333-333333333333', '22222222-2222-2222-2222-222222222222', NOW());