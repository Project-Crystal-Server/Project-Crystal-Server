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

-- Dumping structure for table tetra_master.characters_options
CREATE TABLE IF NOT EXISTS `characters_options` (
  `polId` bigint(20) unsigned NOT NULL,
  `cardPlacement` tinyint(4) NOT NULL DEFAULT '0',
  `vibrationEnabled` tinyint(4) NOT NULL DEFAULT '0',
  `seVolume` tinyint(4) NOT NULL DEFAULT '2',
  `bgmVolume` tinyint(4) NOT NULL DEFAULT '3',
  `acceptTradeRequests` tinyint(4) NOT NULL DEFAULT '1',
  `hideRankingName` tinyint(4) NOT NULL DEFAULT '0',
  `autoDisplayMembers` tinyint(4) NOT NULL DEFAULT '0',
  `autoDisplayChat` tinyint(4) NOT NULL DEFAULT '0',
  `chatWindowSize` tinyint(4) NOT NULL DEFAULT '5',
  `chatWindowTransparency` tinyint(4) NOT NULL DEFAULT '60',
  `linkHandles` tinyint(4) NOT NULL DEFAULT '0',
  PRIMARY KEY (`polId`),
  CONSTRAINT `FK_characters_options_characters_2` FOREIGN KEY (`polId`) REFERENCES `characters` (`polId`) ON DELETE CASCADE ON UPDATE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci COMMENT='Client options that can be changed by the user.';

-- Data exporting was unselected.
/*!40101 SET SQL_MODE=IFNULL(@OLD_SQL_MODE, '') */;
/*!40014 SET FOREIGN_KEY_CHECKS=IF(@OLD_FOREIGN_KEY_CHECKS IS NULL, 1, @OLD_FOREIGN_KEY_CHECKS) */;
/*!40101 SET CHARACTER_SET_CLIENT=@OLD_CHARACTER_SET_CLIENT */;
