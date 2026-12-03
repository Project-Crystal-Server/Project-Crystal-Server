-- --------------------------------------------------------
-- Host:                         127.0.0.1
-- Server version:               5.6.17 - MySQL Community Server (GPL)
-- Server OS:                    Win64
-- HeidiSQL Version:             10.1.0.5464
-- --------------------------------------------------------

/*!40101 SET @OLD_CHARACTER_SET_CLIENT=@@CHARACTER_SET_CLIENT */;
/*!40101 SET NAMES utf8 */;
/*!50503 SET NAMES utf8mb4 */;
/*!40014 SET @OLD_FOREIGN_KEY_CHECKS=@@FOREIGN_KEY_CHECKS, FOREIGN_KEY_CHECKS=0 */;
/*!40101 SET @OLD_SQL_MODE=@@SQL_MODE, SQL_MODE='NO_AUTO_VALUE_ON_ZERO' */;

-- Dumping structure for table tetra_master.server_rooms
CREATE TABLE IF NOT EXISTS `server_rooms` (
  `zoneId` smallint(5) unsigned NOT NULL,
  `id` bigint(20) unsigned NOT NULL AUTO_INCREMENT,
  `name` varchar(31) COLLATE utf8mb4_unicode_ci NOT NULL,
  `maxPlayers` int(11) NOT NULL DEFAULT '100',
  `maxTables` int(11) NOT NULL DEFAULT '16',
  `supressChat` tinyint(1) NOT NULL DEFAULT '0',
  `canSetRules` tinyint(1) NOT NULL DEFAULT '0',
  `vsOnly` tinyint(1) NOT NULL DEFAULT '0',
  `wager` int(11) NOT NULL DEFAULT '1000',
  `doubleUp` tinyint(1) unsigned NOT NULL DEFAULT '1',
  `specialTiles` tinyint(1) unsigned NOT NULL DEFAULT '1',
  `chanceBlocks` tinyint(1) unsigned NOT NULL DEFAULT '1',
  `rotatingBlocks` tinyint(1) unsigned NOT NULL DEFAULT '1',
  `quitMode` tinyint(1) unsigned NOT NULL DEFAULT '0',
  `timerNum` tinyint(3) unsigned NOT NULL DEFAULT '2',
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- Dumping data for table tetra_master.server_rooms: ~2 rows (approximately)
/*!40000 ALTER TABLE `server_rooms` DISABLE KEYS */;
INSERT INTO `server_rooms` (`zoneId`, `id`, `name`, `maxPlayers`, `maxTables`, `supressChat`, `canSetRules`, `vsOnly`, `wager`, `doubleUp`, `specialTiles`, `chanceBlocks`, `rotatingBlocks`, `quitMode`, `timerNum`) VALUES
	(1, 1, 'Magis\' Funhouse', 100, 16, 0, 1, 0, 1000, 1, 1, 1, 1, 0, 2),
	(1, 2, 'No Comps, No Customs', 100, 2, 0, 0, 0, 1500, 1, 1, 0, 1, 1, 1);
/*!40000 ALTER TABLE `server_rooms` ENABLE KEYS */;

/*!40101 SET SQL_MODE=IFNULL(@OLD_SQL_MODE, '') */;
/*!40014 SET FOREIGN_KEY_CHECKS=IF(@OLD_FOREIGN_KEY_CHECKS IS NULL, 1, @OLD_FOREIGN_KEY_CHECKS) */;
/*!40101 SET CHARACTER_SET_CLIENT=@OLD_CHARACTER_SET_CLIENT */;
