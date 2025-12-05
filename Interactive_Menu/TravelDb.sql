-- Удаляем старые таблицы (если нужно)
DROP TABLE IF EXISTS "TripItemTravelers";
DROP TABLE IF EXISTS "TripItem";
DROP TABLE IF EXISTS "TripUser";
DROP TABLE IF EXISTS "Notification";

-- Создаем таблицу пользователей
CREATE TABLE "TripUser" (
    "UserId" UUID PRIMARY KEY,
    "TelegramUserId" BIGINT NOT NULL UNIQUE,
    "TelegramUserName" VARCHAR(255) NOT NULL,
    "RegisteredAt" TIMESTAMP NOT NULL
);

-- Создаем таблицу поездок
CREATE TABLE "TripItem" (
    "Id" UUID PRIMARY KEY,
    "UserId" UUID NOT NULL, -- Создатель поездки
    "Name" VARCHAR(100) NOT NULL,
    "Comment" VARCHAR(255),
    "State" INT NOT NULL, -- 0=Planned, 1=Active, 2=Completed
    "StartedAt" TIMESTAMP,
    "FinishedAt" TIMESTAMP,
    "PlannedDateTime" TIMESTAMP NOT NULL, -- Время отправления
    "DepartureLatitude" DOUBLE PRECISION NOT NULL,
    "DepartureLongitude" DOUBLE PRECISION NOT NULL,
    "ArrivalLatitude" DOUBLE PRECISION NOT NULL,
    "ArrivalLongitude" DOUBLE PRECISION NOT NULL,
    "MaxTravelersCount" INT NOT NULL,
    "CreatedAt" TIMESTAMP NOT NULL
);

-- Создаем таблицу для связи многие-ко-многим (попутчики)
CREATE TABLE "TripItemTravelers" (
    "TripItemId" UUID NOT NULL,
    "UserId" UUID NOT NULL,
    "JoinedAt" TIMESTAMP NOT NULL,
    PRIMARY KEY ("TripItemId", "UserId")
);

-- Таблица уведомлений
CREATE TABLE "Notification" (
    "Id" UUID PRIMARY KEY,
    "UserId" UUID NOT NULL,
    "Type" VARCHAR(50) NOT NULL,
    "Text" TEXT NOT NULL,
    "ScheduledAt" TIMESTAMP NOT NULL,
    "IsNotified" BOOLEAN NOT NULL DEFAULT FALSE,
    "NotifiedAt" TIMESTAMP
);

-- Внешние ключи
ALTER TABLE "TripItem" 
ADD CONSTRAINT "FK_TripItem_TripUser" 
FOREIGN KEY ("UserId") REFERENCES "TripUser"("UserId");

ALTER TABLE "TripItemTravelers" 
ADD CONSTRAINT "FK_TripItemTravelers_TripItem" 
FOREIGN KEY ("TripItemId") REFERENCES "TripItem"("Id");

ALTER TABLE "TripItemTravelers" 
ADD CONSTRAINT "FK_TripItemTravelers_TripUser" 
FOREIGN KEY ("UserId") REFERENCES "TripUser"("UserId");

ALTER TABLE "Notification" 
ADD CONSTRAINT "FK_Notification_TripUser" 
FOREIGN KEY ("UserId") REFERENCES "TripUser"("UserId");

-- Индексы
CREATE INDEX "IX_TripItem_UserId" ON "TripItem" ("UserId");
CREATE INDEX "IX_TripItem_State" ON "TripItem" ("State");
CREATE INDEX "IX_TripItem_PlannedDateTime" ON "TripItem" ("PlannedDateTime");
CREATE INDEX "IX_TripItemTravelers_UserId" ON "TripItemTravelers" ("UserId");
CREATE INDEX "IX_TripItemTravelers_TripItemId" ON "TripItemTravelers" ("TripItemId");
CREATE INDEX "IX_Notification_IsNotified_ScheduledAt" ON "Notification" ("IsNotified", "ScheduledAt");