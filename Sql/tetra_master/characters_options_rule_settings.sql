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

-- Dumping structure for table tetra_master.characters_options_rule_settings
CREATE TABLE IF NOT EXISTS `characters_options_rule_settings` (
  `gameId` int(10) unsigned NOT NULL,
  `wager` int(10) unsigned NOT NULL DEFAULT '100',
  `doubleUp` tinyint(1) unsigned NOT NULL DEFAULT '0',
  `specialTile` tinyint(1) unsigned NOT NULL DEFAULT '1',
  `chanceBlock` tinyint(1) unsigned NOT NULL DEFAULT '1',
  `rotatingBlock` tinyint(1) unsigned NOT NULL DEFAULT '1',
  `doubleWager` int(10) unsigned NOT NULL DEFAULT '0',
  `quitMode` tinyint(3) unsigned NOT NULL DEFAULT '1',
  `timeLimit` tinyint(1) unsigned NOT NULL DEFAULT '3',
  PRIMARY KEY (`gameId`),
  CONSTRAINT `FK_characters_options_rule_settings_characters` FOREIGN KEY (`gameId`) REFERENCES `characters` (`gameId`) ON DELETE CASCADE ON UPDATE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- Data exporting was unselected.
/*!40101 SET SQL_MODE=IFNULL(@OLD_SQL_MODE, '') */;
/*!40014 SET FOREIGN_KEY_CHECKS=IF(@OLD_FOREIGN_KEY_CHECKS IS NULL, 1, @OLD_FOREIGN_KEY_CHECKS) */;
/*!40101 SET CHARACTER_SET_CLIENT=@OLD_CHARACTER_SET_CLIENT */;
