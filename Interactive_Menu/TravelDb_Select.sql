-- Получить все активные поездки пользователя
SELECT * FROM "TripItem" WHERE "UserId" = '11111111-1111-1111-1111-111111111111' AND "State" IN (0, 1);

-- Получить все поездки, где пользователь является создателем или попутчиком
SELECT t.* FROM "TripItem" t
LEFT JOIN "TripItemTravelers" tt ON t."Id" = tt."TripItemId"
WHERE (t."UserId" = '11111111-1111-1111-1111-111111111111' OR tt."UserId" = '11111111-1111-1111-1111-111111111111')
AND t."State" IN (0, 1);

-- Получить попутчиков поездки
SELECT u.* FROM "TripUser" u
JOIN "TripItemTravelers" tt ON u."UserId" = tt."UserId"
WHERE tt."TripItemId" = '33333333-3333-3333-3333-333333333333';

-- Получить количество попутчиков в поездке
SELECT COUNT(*) FROM "TripItemTravelers" WHERE "TripItemId" = '33333333-3333-3333-3333-333333333333';

-- Получить поездки на сегодня
SELECT * FROM "TripItem" 
WHERE DATE("PlannedDateTime") = CURRENT_DATE 
AND "State" IN (0, 1);