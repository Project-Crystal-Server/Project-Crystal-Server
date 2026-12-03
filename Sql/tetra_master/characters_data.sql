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

-- Dumping structure for table tetra_master.characters_data
CREATE TABLE IF NOT EXISTS `characters_data` (
  `polId` bigint(20) unsigned NOT NULL,
  `avgRank` int(11) unsigned NOT NULL DEFAULT '0',
  `money` int(11) unsigned NOT NULL DEFAULT '0',
  `cardPower` int(11) unsigned NOT NULL DEFAULT '0',
  `playersBeaten` int(11) unsigned NOT NULL DEFAULT '0',
  `biggestPrize` int(10) unsigned NOT NULL DEFAULT '0',
  `averagePrize` int(10) unsigned NOT NULL DEFAULT '0',
  `grandTotal` int(10) unsigned NOT NULL DEFAULT '0',
  `consecutiveWins` smallint(5) unsigned NOT NULL DEFAULT '0',
  `winningStreak` int(10) unsigned NOT NULL DEFAULT '0',
  `unk` tinyint(3) unsigned NOT NULL DEFAULT '0',
  `nameOfMemorableWin` varchar(32) COLLATE utf8mb4_unicode_ci NOT NULL DEFAULT '',
  `badgeIcon` tinyint(3) unsigned NOT NULL DEFAULT '0',
  `vsGames` smallint(5) unsigned NOT NULL DEFAULT '0',
  `vsRating` int(10) unsigned NOT NULL DEFAULT '0',
  `prizePoints` int(10) unsigned NOT NULL DEFAULT '0',
  PRIMARY KEY (`polId`),
  CONSTRAINT `FK_characters_data_characters` FOREIGN KEY (`polId`) REFERENCES `characters` (`polId`) ON DELETE CASCADE ON UPDATE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci COMMENT='Stores dynamic character data that changes over time.';

-- Data exporting was unselected.
/*!40101 SET SQL_MODE=IFNULL(@OLD_SQL_MODE, '') */;
/*!40014 SET FOREIGN_KEY_CHECKS=IF(@OLD_FOREIGN_KEY_CHECKS IS NULL, 1, @OLD_FOREIGN_KEY_CHECKS) */;
/*!40101 SET CHARACTER_SET_CLIENT=@OLD_CHARACTER_SET_CLIENT */;
