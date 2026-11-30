PRAGMA foreign_keys=OFF;
BEGIN TRANSACTION;
CREATE TABLE `InputActionContexts` (
    `id` INTEGER PRIMARY KEY,
    `name` TEXT
);
INSERT INTO InputActionContexts VALUES(1,'base');
INSERT INTO InputActionContexts VALUES(2,'menu');
INSERT INTO InputActionContexts VALUES(3,'menu-start');
INSERT INTO InputActionContexts VALUES(4,'attack');
INSERT INTO InputActionContexts VALUES(5,'heal');
INSERT INTO InputActionContexts VALUES(6,'list');
INSERT INTO InputActionContexts VALUES(7,'win');
CREATE TABLE `Actions` (
    `id` INTEGER PRIMARY KEY,
    `name` TEXT
);
INSERT INTO Actions VALUES(1,'Switch.Attack');
INSERT INTO Actions VALUES(2,'Switch.Heal');
INSERT INTO Actions VALUES(3,'Return.Base');
INSERT INTO Actions VALUES(4,'Attack.Normal');
INSERT INTO Actions VALUES(5,'Attack.Large');
INSERT INTO Actions VALUES(6,'Heal.Player1');
INSERT INTO Actions VALUES(7,'Heal.Player2');
INSERT INTO Actions VALUES(8,'Heal.Player3');
INSERT INTO Actions VALUES(9,'Heal.Player4');
INSERT INTO Actions VALUES(10,'Menu.Attack');
INSERT INTO Actions VALUES(11,'Menu.Heal');
INSERT INTO Actions VALUES(12,'Menu.Block');
INSERT INTO Actions VALUES(13,'Menu.Blank');
INSERT INTO Actions VALUES(14,'Menu.Return');
INSERT INTO Actions VALUES(15,'Scene.Battle');
INSERT INTO Actions VALUES(16,'Spawn.Enemy');
INSERT INTO Actions VALUES(17,'Spawn.Player');
INSERT INTO Actions VALUES(18,'NOTHING');
INSERT INTO Actions VALUES(19,'Combat.Attack.Normal');
INSERT INTO Actions VALUES(20,'Combat.Attack.Large');
INSERT INTO Actions VALUES(21,'Up');
INSERT INTO Actions VALUES(22,'Down');
INSERT INTO Actions VALUES(23,'Select');
INSERT INTO Actions VALUES(24,'Dungeon.Select');
CREATE TABLE `InputActions` (
    `id` INTEGER PRIMARY KEY,
    `ModuleId` INTEGER,
    `inputId` INTEGER,
    `inputEvent` INTEGER,
    `ActionId` INTEGER,
    FOREIGN KEY (`ModuleId`) REFERENCES `Modules` (`id`),
    FOREIGN KEY (`ActionId`) REFERENCES `Actions` (`id`)
);
INSERT INTO InputActions VALUES(1,1,1,1,3);
INSERT INTO InputActions VALUES(2,1,1,1,14);
INSERT INTO InputActions VALUES(3,1,1,1,24);
INSERT INTO InputActions VALUES(4,1,3,1,1);
INSERT INTO InputActions VALUES(5,1,4,1,2);
INSERT INTO InputActions VALUES(6,1,3,1,19);
INSERT INTO InputActions VALUES(7,1,4,1,20);
INSERT INTO InputActions VALUES(8,1,3,1,10);
INSERT INTO InputActions VALUES(9,1,4,1,11);
INSERT INTO InputActions VALUES(10,1,5,1,12);
INSERT INTO InputActions VALUES(11,1,6,1,13);
INSERT INTO InputActions VALUES(12,1,3,1,6);
INSERT INTO InputActions VALUES(13,1,4,1,7);
INSERT INTO InputActions VALUES(14,1,5,1,8);
INSERT INTO InputActions VALUES(15,1,6,1,9);
INSERT INTO InputActions VALUES(16,1,3,1,21);
INSERT INTO InputActions VALUES(17,1,4,1,22);
INSERT INTO InputActions VALUES(18,1,1,1,23);
INSERT INTO InputActions VALUES(19,1,1,1,15);
CREATE TABLE `Modules` (
    `id` INTEGER PRIMARY KEY,
    `deviceId` TEXT,
    `name` TEXT
);
INSERT INTO Modules VALUES(1,'24:0A:C4:00:01:10','Player');
CREATE TABLE `ModulePins` (
    `id` INTEGER PRIMARY KEY,
    `pinId` INTEGER,
    `inputId` INTEGER,
    `ModuleId` INTEGER NOT NULL,
    FOREIGN KEY (`ModuleId`) REFERENCES `Modules` (`id`)
);
INSERT INTO ModulePins VALUES(1,18,1,1);
INSERT INTO ModulePins VALUES(2,26,3,1);
INSERT INTO ModulePins VALUES(3,12,4,1);
INSERT INTO ModulePins VALUES(4,27,5,1);
INSERT INTO ModulePins VALUES(5,14,6,1);
CREATE TABLE `Systems` (
    `id` INTEGER PRIMARY KEY,
    `name` TEXT
);
INSERT INTO Systems VALUES(1,'movement.left.start');
INSERT INTO Systems VALUES(2,'color.red');
INSERT INTO Systems VALUES(3,'movement.forward.start');
INSERT INTO Systems VALUES(4,'movement.up.start');
INSERT INTO Systems VALUES(5,'movement.left.stop');
INSERT INTO Systems VALUES(6,'movement.forward.stop');
INSERT INTO Systems VALUES(7,'movement.up.stop');
INSERT INTO Systems VALUES(8,'movement.down.start');
INSERT INTO Systems VALUES(9,'movement.down.stop');
INSERT INTO Systems VALUES(10,'movement.right.start');
INSERT INTO Systems VALUES(11,'movement.right.stop');
INSERT INTO Systems VALUES(12,'spawn.entity');
INSERT INTO Systems VALUES(13,'health.heal');
INSERT INTO Systems VALUES(14,'movement.backward.start');
INSERT INTO Systems VALUES(15,'movement.backward.stop');
INSERT INTO Systems VALUES(16,'color.random');
INSERT INTO Systems VALUES(17,'color.green');
INSERT INTO Systems VALUES(18,'color.basic');
INSERT INTO Systems VALUES(19,'render.color');
INSERT INTO Systems VALUES(20,'render.text');
INSERT INTO Systems VALUES(21,'render.actions');
INSERT INTO Systems VALUES(22,'combat.attack.calculate');
INSERT INTO Systems VALUES(23,'combat.attack.apply');
INSERT INTO Systems VALUES(24,'combat.attack.large');
INSERT INTO Systems VALUES(25,'health.update');
INSERT INTO Systems VALUES(26,'wait');
INSERT INTO Systems VALUES(27,'scene.switch');
INSERT INTO Systems VALUES(28,'spawn.puzzle.piece');
INSERT INTO Systems VALUES(29,'context.switch');
INSERT INTO Systems VALUES(30,'block');
INSERT INTO Systems VALUES(31,'enemy.ai.attack');
INSERT INTO Systems VALUES(32,'test.print');
INSERT INTO Systems VALUES(33,'list.up');
INSERT INTO Systems VALUES(34,'list.down');
INSERT INTO Systems VALUES(35,'list.update');
INSERT INTO Systems VALUES(36,'list.select');
INSERT INTO Systems VALUES(37,'dungeon.get');
INSERT INTO Systems VALUES(38,'dungeons.pull');
CREATE TABLE `RoomEvents` (
    `id` INTEGER PRIMARY KEY,
    `name` TEXT,
    `ready` INTEGER,
    `cooldown` REAL,
    `currentCooldown` REAL
);
INSERT INTO RoomEvents VALUES(1,'Base Context',0,0,0);
INSERT INTO RoomEvents VALUES(2,'Combat Context',0,0,0);
INSERT INTO RoomEvents VALUES(3,'Heal Context',0,20,0);
INSERT INTO RoomEvents VALUES(4,'Spawn Enemy',0,0,0);
INSERT INTO RoomEvents VALUES(5,'Spawn Player',0,0,0);
INSERT INTO RoomEvents VALUES(6,'Spawn Win',0,0,0);
INSERT INTO RoomEvents VALUES(7,'Attack Normal',0,0,0);
INSERT INTO RoomEvents VALUES(8,'Attack Large',0,0,0);
INSERT INTO RoomEvents VALUES(9,'Heal Player 1',0,0,0);
INSERT INTO RoomEvents VALUES(10,'Heal Player 2',0,0,0);
INSERT INTO RoomEvents VALUES(11,'Heal Player 3',0,0,0);
INSERT INTO RoomEvents VALUES(12,'Heal Player 4',0,0,0);
INSERT INTO RoomEvents VALUES(13,'Menu Return',0,0,0);
INSERT INTO RoomEvents VALUES(14,'Switch to Battle',0,0,0);
INSERT INTO RoomEvents VALUES(15,'Menu Attack',0,0,0);
INSERT INTO RoomEvents VALUES(16,'Menu Heal',0,0,0);
INSERT INTO RoomEvents VALUES(17,'Menu Block',0,0,0);
INSERT INTO RoomEvents VALUES(18,'Menu Blank',0,0,0);
INSERT INTO RoomEvents VALUES(19,'Enemy Attack',0,10,0);
INSERT INTO RoomEvents VALUES(20,'List Up',0,0,0);
INSERT INTO RoomEvents VALUES(21,'List Down',0,0,0);
INSERT INTO RoomEvents VALUES(22,'Select From List',0,0,0);
INSERT INTO RoomEvents VALUES(23,'Switch to Dungeon Select',0,0,0);
CREATE TABLE `Parameters` (
    `id` INTEGER PRIMARY KEY,
    `name` TEXT,
    `value` TEXT,
    `RoomEventId` INTEGER NOT NULL,
    FOREIGN KEY (`RoomEventId`) REFERENCES `RoomEvents` (`id`)
);
INSERT INTO Parameters VALUES(1,'context','base',1);
INSERT INTO Parameters VALUES(2,'context','attack',2);
INSERT INTO Parameters VALUES(3,'context','heal',3);
INSERT INTO Parameters VALUES(4,'entity.tag','skeleton_minion',4);
INSERT INTO Parameters VALUES(5,'entity.tag','player1',5);
INSERT INTO Parameters VALUES(6,'entity.tag','Win',6);
INSERT INTO Parameters VALUES(7,'player.tag','skeleton_minion',7);
INSERT INTO Parameters VALUES(8,'player.tag','skeleton_minion',8);
INSERT INTO Parameters VALUES(9,'player.tag','player1',9);
INSERT INTO Parameters VALUES(10,'player.tag','player1',10);
INSERT INTO Parameters VALUES(11,'player.tag','player1',11);
INSERT INTO Parameters VALUES(12,'player.tag','player1',12);
INSERT INTO Parameters VALUES(13,'context','menu-start',13);
INSERT INTO Parameters VALUES(14,'text','This lets you return to the main button layout from any action selection you might be doing. (Healing, Attacking) \n THE NEXT TIME THIS BUTTON IS PRESSED THE GAME WILL START',13);
INSERT INTO Parameters VALUES(15,'sceneName','Main',14);
INSERT INTO Parameters VALUES(16,'text','This lets you select the attack you wish to perform. Either the top button for a light attack or the bottom button for a heavy attack.',15);
INSERT INTO Parameters VALUES(17,'text','This lets you select the player you which to heal using the 4 buttons in the diamond pattern.',16);
INSERT INTO Parameters VALUES(18,'text','This lets you block the next attack within 2 seconds (NOT IMPLEMENTED)',17);
INSERT INTO Parameters VALUES(19,'text','This button does not do anything in the current context. but action selections may use this button. (Healing, Attacking)',18);
INSERT INTO Parameters VALUES(20,'player.tag','player1',19);
INSERT INTO Parameters VALUES(21,'sceneName','DungeonSelect',23);
INSERT INTO Parameters VALUES(22,'context','list',23);
CREATE TABLE `Dungeons` (
    `id` INTEGER PRIMARY KEY,
    `name` TEXT,
    `EnemyId` INTEGER,
    FOREIGN KEY (`EnemyId`) REFERENCES `Enemies` (`id`)
);
INSERT INTO Dungeons VALUES(1,'Main',1);
INSERT INTO Dungeons VALUES(2,'Forest',2);
INSERT INTO Dungeons VALUES(3,'Mountain',3);
CREATE TABLE `Enemies` (
    `id` INTEGER PRIMARY KEY,
    `name` TEXT
);
INSERT INTO Enemies VALUES(1,'skeleton_minion');
INSERT INTO Enemies VALUES(2,'billy');
INSERT INTO Enemies VALUES(3,'guy');
INSERT INTO Enemies VALUES(4,'homie');
CREATE TABLE `Players` (
    `id` INTEGER PRIMARY KEY,
    `name` TEXT,
    `InventoryId` INTEGER,
    FOREIGN KEY (`InventoryId`) REFERENCES `Inventories` (`id`)
);
CREATE TABLE `Items` (
    `id` INTEGER PRIMARY KEY,
    `name` TEXT
);
INSERT INTO Items VALUES(1,'Wood');
CREATE TABLE `Inventories` (
    `id` INTEGER PRIMARY KEY
);
CREATE TABLE `InventoryItems` (
    `id` INTEGER PRIMARY KEY,
    `ItemId` INTEGER,
    `InventoryId` INTEGER,
    `count` INTEGER,
    FOREIGN KEY (`ItemId`) REFERENCES `Items` (`id`),
    FOREIGN KEY (`InventoryId`) REFERENCES `Inventories` (`id`)
);
CREATE TABLE `CraftingRecipeItems` (
    `id` INTEGER PRIMARY KEY,
    `count` INTEGER,
    `CraftingRecipeId` INTEGER NOT NULL,
    FOREIGN KEY (`CraftingRecipeId`) REFERENCES `CraftingRecipes` (`id`)
);
CREATE TABLE `CraftingRecipes` (
    `id` INTEGER PRIMARY KEY,
    `WeaponId` INTEGER,
    FOREIGN KEY (`WeaponId`) REFERENCES `Weapons` (`id`)
);
CREATE TABLE `Weapons` (
    `id` INTEGER PRIMARY KEY,
    `name` TEXT,
    `damage` INTEGER
);
CREATE TABLE `InputActionContextInputActions` (
    `Id` INTEGER PRIMARY KEY AUTOINCREMENT,
    `InputActionContextId` INTEGER NOT NULL,
    `InputActionId` INTEGER NOT NULL,
    `Position` INTEGER NOT NULL,
    UNIQUE (`InputActionContextId`, `Position`),
    FOREIGN KEY (`InputActionContextId`) REFERENCES `InputActionContexts` (`id`),
    FOREIGN KEY (`InputActionId`) REFERENCES `InputActions` (`id`)
);
INSERT INTO InputActionContextInputActions VALUES(64,2,2,0);
INSERT INTO InputActionContextInputActions VALUES(65,2,8,1);
INSERT INTO InputActionContextInputActions VALUES(66,2,9,2);
INSERT INTO InputActionContextInputActions VALUES(67,2,10,3);
INSERT INTO InputActionContextInputActions VALUES(68,2,11,4);
INSERT INTO InputActionContextInputActions VALUES(75,4,1,0);
INSERT INTO InputActionContextInputActions VALUES(76,4,6,1);
INSERT INTO InputActionContextInputActions VALUES(77,4,7,2);
INSERT INTO InputActionContextInputActions VALUES(79,1,1,0);
INSERT INTO InputActionContextInputActions VALUES(80,1,4,1);
INSERT INTO InputActionContextInputActions VALUES(81,1,5,2);
INSERT INTO InputActionContextInputActions VALUES(82,5,1,0);
INSERT INTO InputActionContextInputActions VALUES(83,6,16,0);
INSERT INTO InputActionContextInputActions VALUES(84,6,17,1);
INSERT INTO InputActionContextInputActions VALUES(85,6,18,2);
INSERT INTO InputActionContextInputActions VALUES(87,3,8,0);
INSERT INTO InputActionContextInputActions VALUES(88,3,9,1);
INSERT INTO InputActionContextInputActions VALUES(89,3,10,2);
INSERT INTO InputActionContextInputActions VALUES(90,3,11,3);
INSERT INTO InputActionContextInputActions VALUES(91,3,3,4);
CREATE TABLE `RoomEventActions` (
    `Id` INTEGER PRIMARY KEY AUTOINCREMENT,
    `RoomEventId` INTEGER NOT NULL,
    `ActionId` INTEGER NOT NULL,
    `Position` INTEGER NOT NULL,
    UNIQUE (`RoomEventId`, `Position`),
    FOREIGN KEY (`RoomEventId`) REFERENCES `RoomEvents` (`id`),
    FOREIGN KEY (`ActionId`) REFERENCES `Actions` (`id`)
);
CREATE TABLE `RoomEventRequirements` (
    `Id` INTEGER PRIMARY KEY AUTOINCREMENT,
    `RoomEventId` INTEGER NOT NULL,
    `ActionId` INTEGER NOT NULL,
    `Position` INTEGER NOT NULL,
    UNIQUE (`RoomEventId`, `Position`),
    FOREIGN KEY (`RoomEventId`) REFERENCES `RoomEvents` (`id`),
    FOREIGN KEY (`ActionId`) REFERENCES `Actions` (`id`)
);
INSERT INTO RoomEventRequirements VALUES(2,1,3,0);
INSERT INTO RoomEventRequirements VALUES(7,2,1,0);
INSERT INTO RoomEventRequirements VALUES(9,4,16,0);
INSERT INTO RoomEventRequirements VALUES(10,5,17,0);
INSERT INTO RoomEventRequirements VALUES(13,7,19,0);
INSERT INTO RoomEventRequirements VALUES(15,8,20,0);
INSERT INTO RoomEventRequirements VALUES(18,10,7,0);
INSERT INTO RoomEventRequirements VALUES(19,9,6,0);
INSERT INTO RoomEventRequirements VALUES(22,11,8,0);
INSERT INTO RoomEventRequirements VALUES(23,12,9,0);
INSERT INTO RoomEventRequirements VALUES(27,13,14,0);
INSERT INTO RoomEventRequirements VALUES(33,3,2,0);
INSERT INTO RoomEventRequirements VALUES(34,15,10,0);
INSERT INTO RoomEventRequirements VALUES(35,16,11,0);
INSERT INTO RoomEventRequirements VALUES(36,17,12,0);
INSERT INTO RoomEventRequirements VALUES(37,18,13,0);
INSERT INTO RoomEventRequirements VALUES(39,6,18,0);
INSERT INTO RoomEventRequirements VALUES(42,20,21,0);
INSERT INTO RoomEventRequirements VALUES(43,21,22,0);
INSERT INTO RoomEventRequirements VALUES(53,14,15,0);
INSERT INTO RoomEventRequirements VALUES(58,23,24,0);
INSERT INTO RoomEventRequirements VALUES(62,22,23,0);
CREATE TABLE `RoomEventSystems` (
    `Id` INTEGER PRIMARY KEY AUTOINCREMENT,
    `RoomEventId` INTEGER NOT NULL,
    `SystemId` INTEGER NOT NULL,
    `Position` INTEGER NOT NULL,
    UNIQUE (`RoomEventId`, `Position`),
    FOREIGN KEY (`RoomEventId`) REFERENCES `RoomEvents` (`id`),
    FOREIGN KEY (`SystemId`) REFERENCES `Systems` (`id`)
);
INSERT INTO RoomEventSystems VALUES(1,1,29,0);
INSERT INTO RoomEventSystems VALUES(4,2,29,0);
INSERT INTO RoomEventSystems VALUES(5,4,12,0);
INSERT INTO RoomEventSystems VALUES(6,5,12,0);
INSERT INTO RoomEventSystems VALUES(8,7,22,0);
INSERT INTO RoomEventSystems VALUES(9,7,23,1);
INSERT INTO RoomEventSystems VALUES(10,7,25,2);
INSERT INTO RoomEventSystems VALUES(11,8,22,0);
INSERT INTO RoomEventSystems VALUES(12,8,24,1);
INSERT INTO RoomEventSystems VALUES(13,8,25,2);
INSERT INTO RoomEventSystems VALUES(16,10,13,0);
INSERT INTO RoomEventSystems VALUES(17,10,25,1);
INSERT INTO RoomEventSystems VALUES(18,9,13,0);
INSERT INTO RoomEventSystems VALUES(19,9,25,1);
INSERT INTO RoomEventSystems VALUES(20,11,13,0);
INSERT INTO RoomEventSystems VALUES(21,11,25,1);
INSERT INTO RoomEventSystems VALUES(22,12,13,0);
INSERT INTO RoomEventSystems VALUES(23,12,25,1);
INSERT INTO RoomEventSystems VALUES(27,13,20,0);
INSERT INTO RoomEventSystems VALUES(28,13,29,1);
INSERT INTO RoomEventSystems VALUES(29,13,21,2);
INSERT INTO RoomEventSystems VALUES(35,3,29,0);
INSERT INTO RoomEventSystems VALUES(38,15,20,0);
INSERT INTO RoomEventSystems VALUES(39,15,21,1);
INSERT INTO RoomEventSystems VALUES(40,16,20,0);
INSERT INTO RoomEventSystems VALUES(41,16,21,1);
INSERT INTO RoomEventSystems VALUES(42,17,20,0);
INSERT INTO RoomEventSystems VALUES(43,17,21,1);
INSERT INTO RoomEventSystems VALUES(44,18,20,0);
INSERT INTO RoomEventSystems VALUES(45,18,21,1);
INSERT INTO RoomEventSystems VALUES(48,6,12,0);
INSERT INTO RoomEventSystems VALUES(51,19,31,0);
INSERT INTO RoomEventSystems VALUES(52,19,25,1);
INSERT INTO RoomEventSystems VALUES(53,20,33,0);
INSERT INTO RoomEventSystems VALUES(54,20,35,1);
INSERT INTO RoomEventSystems VALUES(55,21,34,0);
INSERT INTO RoomEventSystems VALUES(56,21,35,1);
INSERT INTO RoomEventSystems VALUES(75,14,27,0);
INSERT INTO RoomEventSystems VALUES(92,23,27,0);
INSERT INTO RoomEventSystems VALUES(93,23,38,1);
INSERT INTO RoomEventSystems VALUES(94,23,35,2);
INSERT INTO RoomEventSystems VALUES(95,23,29,3);
INSERT INTO RoomEventSystems VALUES(107,22,36,0);
INSERT INTO RoomEventSystems VALUES(108,22,37,1);
INSERT INTO RoomEventSystems VALUES(109,22,27,2);
INSERT INTO RoomEventSystems VALUES(110,22,12,3);
CREATE TABLE `RoomEventOutputs` (
    `Id` INTEGER PRIMARY KEY AUTOINCREMENT,
    `RoomEventId` INTEGER NOT NULL,
    `ActionId` INTEGER NOT NULL,
    `Position` INTEGER NOT NULL,
    UNIQUE (`RoomEventId`, `Position`),
    FOREIGN KEY (`RoomEventId`) REFERENCES `RoomEvents` (`id`),
    FOREIGN KEY (`ActionId`) REFERENCES `Actions` (`id`)
);
INSERT INTO RoomEventOutputs VALUES(1,7,3,0);
INSERT INTO RoomEventOutputs VALUES(2,8,3,0);
INSERT INTO RoomEventOutputs VALUES(3,10,3,0);
INSERT INTO RoomEventOutputs VALUES(4,9,3,0);
INSERT INTO RoomEventOutputs VALUES(5,11,3,0);
INSERT INTO RoomEventOutputs VALUES(6,12,3,0);
INSERT INTO RoomEventOutputs VALUES(14,14,16,0);
INSERT INTO RoomEventOutputs VALUES(15,14,17,1);
INSERT INTO RoomEventOutputs VALUES(16,14,3,2);
INSERT INTO RoomEventOutputs VALUES(32,22,17,0);
INSERT INTO RoomEventOutputs VALUES(33,22,3,1);
CREATE TABLE `Systems_Requirements` (
    `Id` INTEGER PRIMARY KEY AUTOINCREMENT,
    `SystemId` INTEGER NOT NULL,
    `Position` INTEGER NOT NULL,
    `Value` TEXT NOT NULL,
    UNIQUE (`SystemId`, `Position`),
    FOREIGN KEY (`SystemId`) REFERENCES `Systems` (`id`)
);
INSERT INTO Systems_Requirements VALUES(1,12,0,'entity.tag');
INSERT INTO Systems_Requirements VALUES(2,13,0,'player.tag');
INSERT INTO Systems_Requirements VALUES(3,19,0,'r');
INSERT INTO Systems_Requirements VALUES(4,19,1,'g');
INSERT INTO Systems_Requirements VALUES(5,19,2,'b');
INSERT INTO Systems_Requirements VALUES(6,19,3,'a');
INSERT INTO Systems_Requirements VALUES(7,20,0,'text');
INSERT INTO Systems_Requirements VALUES(8,23,0,'damage');
INSERT INTO Systems_Requirements VALUES(9,24,0,'damage');
INSERT INTO Systems_Requirements VALUES(10,25,0,'player.tag');
INSERT INTO Systems_Requirements VALUES(11,27,0,'sceneName');
INSERT INTO Systems_Requirements VALUES(12,29,0,'context');
INSERT INTO Systems_Requirements VALUES(13,32,0,'message');
INSERT INTO Systems_Requirements VALUES(14,37,0,'selection');
CREATE TABLE `Systems_Outputs` (
    `Id` INTEGER PRIMARY KEY AUTOINCREMENT,
    `SystemId` INTEGER NOT NULL,
    `Position` INTEGER NOT NULL,
    `Value` TEXT NOT NULL,
    UNIQUE (`SystemId`, `Position`),
    FOREIGN KEY (`SystemId`) REFERENCES `Systems` (`id`)
);
INSERT INTO Systems_Outputs VALUES(1,2,0,'r');
INSERT INTO Systems_Outputs VALUES(2,2,1,'g');
INSERT INTO Systems_Outputs VALUES(3,2,2,'b');
INSERT INTO Systems_Outputs VALUES(4,2,3,'a');
INSERT INTO Systems_Outputs VALUES(5,16,0,'r');
INSERT INTO Systems_Outputs VALUES(6,16,1,'g');
INSERT INTO Systems_Outputs VALUES(7,16,2,'b');
INSERT INTO Systems_Outputs VALUES(8,16,3,'a');
INSERT INTO Systems_Outputs VALUES(9,17,0,'r');
INSERT INTO Systems_Outputs VALUES(10,17,1,'g');
INSERT INTO Systems_Outputs VALUES(11,17,2,'b');
INSERT INTO Systems_Outputs VALUES(12,17,3,'a');
INSERT INTO Systems_Outputs VALUES(13,18,0,'r');
INSERT INTO Systems_Outputs VALUES(14,18,1,'g');
INSERT INTO Systems_Outputs VALUES(15,18,2,'b');
INSERT INTO Systems_Outputs VALUES(16,18,3,'a');
INSERT INTO Systems_Outputs VALUES(17,22,0,'damage');
INSERT INTO Systems_Outputs VALUES(18,36,0,'selection');
INSERT INTO Systems_Outputs VALUES(19,37,0,'sceneName');
INSERT INTO Systems_Outputs VALUES(20,37,1,'entity.tag');
PRAGMA writable_schema=ON;
CREATE TABLE IF NOT EXISTS sqlite_sequence(name,seq);
DELETE FROM sqlite_sequence;
INSERT INTO sqlite_sequence VALUES('InputActionContextInputActions',92);
INSERT INTO sqlite_sequence VALUES('Systems_Outputs',20);
INSERT INTO sqlite_sequence VALUES('Systems_Requirements',14);
INSERT INTO sqlite_sequence VALUES('RoomEventRequirements',62);
INSERT INTO sqlite_sequence VALUES('RoomEventSystems',110);
INSERT INTO sqlite_sequence VALUES('RoomEventOutputs',33);
CREATE INDEX `IX_InputActionContextInputActions_InputActionId` ON `InputActionContextInputActions` (`InputActionId`);
CREATE INDEX `IX_RoomEventActions_ActionId` ON `RoomEventActions` (`ActionId`);
CREATE INDEX `IX_RoomEventRequirements_ActionId` ON `RoomEventRequirements` (`ActionId`);
CREATE INDEX `IX_RoomEventSystems_SystemId` ON `RoomEventSystems` (`SystemId`);
CREATE INDEX `IX_RoomEventOutputs_ActionId` ON `RoomEventOutputs` (`ActionId`);
CREATE INDEX `IX_Systems_Requirements_SystemId` ON `Systems_Requirements` (`SystemId`);
CREATE INDEX `IX_Systems_Outputs_SystemId` ON `Systems_Outputs` (`SystemId`);
PRAGMA writable_schema=OFF;
COMMIT;
