-- Tetra Master server DB

CREATE DATABASE IF NOT EXISTS `tetra_master` DEFAULT CHARACTER SET utf8mb4;
USE `tetra_master`;

-- Player identity
CREATE TABLE `characters` (
  `polId`          BIGINT UNSIGNED   NOT NULL,
  `gameId`         INT UNSIGNED      NOT NULL,
  `characterName`  VARCHAR(16)       NOT NULL DEFAULT '',
  `linkedHandleId` BIGINT UNSIGNED   NOT NULL DEFAULT 0,
  `language`       TINYINT UNSIGNED  NOT NULL DEFAULT 0,
  `guild`          TINYINT UNSIGNED  NOT NULL DEFAULT 0,
  `lastUpdated`    TIMESTAMP(3)      NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  PRIMARY KEY (`polId`),
  UNIQUE KEY `gameId` (`gameId`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- Stats
CREATE TABLE `characters_data` (
  `polId`              BIGINT UNSIGNED   NOT NULL,
  `avgRank`            INT UNSIGNED      NOT NULL DEFAULT 0,
  `money`              INT UNSIGNED      NOT NULL DEFAULT 0,
  `playersBeaten`      INT UNSIGNED      NOT NULL DEFAULT 0,
  `biggestPrize`       INT UNSIGNED      NOT NULL DEFAULT 0,
  `averagePrize`       INT UNSIGNED      NOT NULL DEFAULT 0,
  `grandTotal`         INT UNSIGNED      NOT NULL DEFAULT 0,
  `consecutiveWins`    SMALLINT UNSIGNED NOT NULL DEFAULT 0,
  `winningStreak`      INT UNSIGNED      NOT NULL DEFAULT 0,
  `unk`                TINYINT UNSIGNED  NOT NULL DEFAULT 0,
  `nameOfMemorableWin` VARCHAR(32)       NOT NULL DEFAULT '',
  `badgeIcon`          TINYINT UNSIGNED  NOT NULL DEFAULT 0,
  `vsGames`            SMALLINT UNSIGNED NOT NULL DEFAULT 0,
  `vsRating`           INT UNSIGNED      NOT NULL DEFAULT 0,
  `prizePoints`        INT UNSIGNED      NOT NULL DEFAULT 0,
  `lastUpdated`        TIMESTAMP(3)      NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  PRIMARY KEY (`polId`),
  CONSTRAINT `fk_data_char` FOREIGN KEY (`polId`) REFERENCES `characters` (`polId`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- Card list, 1000 x 0xC bytes
CREATE TABLE `characters_data_cards` (
  `polId`          BIGINT UNSIGNED NOT NULL,
  `cardListBinary` BLOB            NULL,
  `lastUpdated`    TIMESTAMP(3)    NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  PRIMARY KEY (`polId`),
  CONSTRAINT `fk_cards_char` FOREIGN KEY (`polId`) REFERENCES `characters` (`polId`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- Client options
CREATE TABLE `characters_options` (
  `polId`                  BIGINT UNSIGNED  NOT NULL,
  `cardPlacement`          TINYINT UNSIGNED NOT NULL DEFAULT 0,
  `vibrationEnabled`       TINYINT UNSIGNED NOT NULL DEFAULT 0,
  `seVolume`               TINYINT UNSIGNED NOT NULL DEFAULT 0,
  `bgmVolume`              TINYINT UNSIGNED NOT NULL DEFAULT 0,
  `acceptTradeRequests`    TINYINT UNSIGNED NOT NULL DEFAULT 0,
  `hideRankingName`        TINYINT UNSIGNED NOT NULL DEFAULT 0,
  `autoDisplayMembers`     TINYINT UNSIGNED NOT NULL DEFAULT 0,
  `autoDisplayChat`        TINYINT UNSIGNED NOT NULL DEFAULT 0,
  `chatWindowSize`         TINYINT UNSIGNED NOT NULL DEFAULT 8,
  `chatWindowTransparency` TINYINT UNSIGNED NOT NULL DEFAULT 60,
  `linkHandles`            TINYINT UNSIGNED NOT NULL DEFAULT 0,
  `deckName1`              VARCHAR(16)      NOT NULL DEFAULT '',
  `deckName2`              VARCHAR(16)      NOT NULL DEFAULT '',
  `lastUpdated`            TIMESTAMP(3)     NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  PRIMARY KEY (`polId`),
  CONSTRAINT `fk_options_char` FOREIGN KEY (`polId`) REFERENCES `characters` (`polId`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- Saved table rules
CREATE TABLE `characters_options_rule_settings` (
  `polId`         BIGINT UNSIGNED  NOT NULL,
  `gameId`        INT UNSIGNED     NOT NULL,
  `wager`         INT UNSIGNED     NOT NULL DEFAULT 0,
  `doubleUp`      TINYINT UNSIGNED NOT NULL DEFAULT 0,
  `specialTile`   TINYINT UNSIGNED NOT NULL DEFAULT 0,
  `chanceBlock`   TINYINT UNSIGNED NOT NULL DEFAULT 0,
  `rotatingBlock` TINYINT UNSIGNED NOT NULL DEFAULT 0,
  `quitMode`      TINYINT UNSIGNED NOT NULL DEFAULT 0,
  `timeLimit`     TINYINT UNSIGNED NOT NULL DEFAULT 0,
  `lastUpdated`   TIMESTAMP(3)     NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  PRIMARY KEY (`polId`),
  UNIQUE KEY `gameId` (`gameId`),
  CONSTRAINT `fk_rules_char` FOREIGN KEY (`polId`) REFERENCES `characters` (`polId`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- Saved table restrictions
CREATE TABLE `characters_options_table_settings` (
  `polId`         BIGINT UNSIGNED  NOT NULL,
  `gameId`        INT UNSIGNED     NOT NULL,
  `observeType`   TINYINT UNSIGNED NOT NULL DEFAULT 0,
  `doubleWager`   INT UNSIGNED     NOT NULL DEFAULT 0,
  `hasPassword`   TINYINT UNSIGNED NOT NULL DEFAULT 0,
  `tablePassword` VARCHAR(11)      NOT NULL DEFAULT '',
  `lastUpdated`   TIMESTAMP(3)     NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
  PRIMARY KEY (`polId`),
  UNIQUE KEY `gameId` (`gameId`),
  CONSTRAINT `fk_table_char` FOREIGN KEY (`polId`) REFERENCES `characters` (`polId`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- Lobby zones
CREATE TABLE `server_zones` (
  `id`           SMALLINT UNSIGNED NOT NULL,
  `name`         VARCHAR(32)       NOT NULL,
  `langCode`     VARCHAR(2)        NOT NULL,
  `isEvent`      TINYINT(1)        NOT NULL DEFAULT 0,
  `releaseCode`  TINYINT UNSIGNED  NOT NULL DEFAULT 0,
  `platformCode` TINYINT UNSIGNED  NOT NULL DEFAULT 0,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- Rooms per zone
CREATE TABLE `server_rooms` (
  `id`             BIGINT UNSIGNED   NOT NULL,
  `zoneId`         SMALLINT UNSIGNED NOT NULL,
  `name`           VARCHAR(32)       NOT NULL,
  `maxTables`      INT UNSIGNED      NOT NULL,
  `maxPlayers`     INT UNSIGNED      NOT NULL,
  `wager`          INT UNSIGNED      NOT NULL DEFAULT 0,
  `doubleUp`       TINYINT(1)        NOT NULL DEFAULT 0,
  `specialTiles`   TINYINT(1)        NOT NULL DEFAULT 0,
  `chanceBlocks`   TINYINT(1)        NOT NULL DEFAULT 0,
  `rotatingBlocks` TINYINT(1)        NOT NULL DEFAULT 0,
  `quitMode`       TINYINT UNSIGNED  NOT NULL DEFAULT 0,
  `timerNum`       TINYINT UNSIGNED  NOT NULL DEFAULT 0,
  `canSetRules`    TINYINT(1)        NOT NULL DEFAULT 0,
  `vsOnly`         TINYINT(1)        NOT NULL DEFAULT 0,
  `supressChat`    TINYINT(1)        NOT NULL DEFAULT 0,
  PRIMARY KEY (`id`),
  KEY `zoneId` (`zoneId`),
  CONSTRAINT `fk_room_zone` FOREIGN KEY (`zoneId`) REFERENCES `server_zones` (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
