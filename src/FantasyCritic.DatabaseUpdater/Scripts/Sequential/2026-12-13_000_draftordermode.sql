CREATE TABLE `tbl_settings_draftordermode` (
	`DraftOrderMode` VARCHAR(50) NOT NULL COLLATE 'utf8mb4_0900_ai_ci',
	PRIMARY KEY (`DraftOrderMode`) USING BTREE
)
COLLATE='utf8mb4_0900_ai_ci'
ENGINE=InnoDB
;

INSERT INTO `tbl_settings_draftordermode` (`DraftOrderMode`) VALUES ('Linear');
INSERT INTO `tbl_settings_draftordermode` (`DraftOrderMode`) VALUES ('Snake');

ALTER TABLE `tbl_league_draft`
	ADD COLUMN `StandardGameDraftOrderMode` VARCHAR(50) NOT NULL DEFAULT 'Snake' AFTER `CounterPicksMustBeFromThisDraft`,
	ADD COLUMN `CounterPickDraftOrderMode` VARCHAR(50) NOT NULL DEFAULT 'Snake' AFTER `StandardGameDraftOrderMode`,
	ADD CONSTRAINT `FK_tbl_league_draft_tbl_settings_draftordermode` FOREIGN KEY (`StandardGameDraftOrderMode`) REFERENCES `tbl_settings_draftordermode` (`DraftOrderMode`) ON UPDATE NO ACTION ON DELETE NO ACTION,
	ADD CONSTRAINT `FK_tbl_league_draft_tbl_settings_draftordermode_2` FOREIGN KEY (`CounterPickDraftOrderMode`) REFERENCES `tbl_settings_draftordermode` (`DraftOrderMode`) ON UPDATE NO ACTION ON DELETE NO ACTION;

ALTER TABLE `tbl_league_draft`
	CHANGE COLUMN `StandardGameDraftOrderMode` `StandardGameDraftOrderMode` VARCHAR(50) NOT NULL COLLATE 'utf8mb4_0900_ai_ci' AFTER `CounterPicksMustBeFromThisDraft`,
	CHANGE COLUMN `CounterPickDraftOrderMode` `CounterPickDraftOrderMode` VARCHAR(50) NOT NULL COLLATE 'utf8mb4_0900_ai_ci' AFTER `StandardGameDraftOrderMode`;
