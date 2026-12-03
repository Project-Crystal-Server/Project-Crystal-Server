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

-- Dumping structure for table tetra_master.server_zones
CREATE TABLE IF NOT EXISTS `server_zones` (
  `id` smallint(5) unsigned DEFAULT NULL,
  `name` varchar(32) COLLATE utf8mb4_unicode_ci DEFAULT NULL,
  `langCode` char(3) COLLATE utf8mb4_unicode_ci DEFAULT NULL,
  `isEvent` tinyint(1) unsigned DEFAULT NULL,
  `releaseCode` tinyint(1) unsigned DEFAULT '1',
  `platformCode` tinyint(3) unsigned DEFAULT '2'
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- Dumping data for table tetra_master.server_zones: ~2 rows (approximately)
/*!40000 ALTER TABLE `server_zones` DISABLE KEYS */;
INSERT INTO `server_zones` (`id`, `name`, `langCode`, `isEvent`, `releaseCode`, `platformCode`) VALUES
	(1, 'Mermaid\'s Dreamworld', 'EN', 0, 0, 0),
	(2, 'Dragon King\'s Dance Hall', 'EN', 0, 0, 0);
/*!40000 ALTER TABLE `server_zones` ENABLE KEYS */;

/*!40101 SET SQL_MODE=IFNULL(@OLD_SQL_MODE, '') */;
/*!40014 SET FOREIGN_KEY_CHECKS=IF(@OLD_FOREIGN_KEY_CHECKS IS NULL, 1, @OLD_FOREIGN_KEY_CHECKS) */;
/*!40101 SET CHARACTER_SET_CLIENT=@OLD_CHARACTER_SET_CLIENT */;
