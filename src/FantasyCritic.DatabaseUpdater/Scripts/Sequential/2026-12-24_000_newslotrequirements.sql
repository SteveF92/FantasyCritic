RENAME TABLE tbl_league_slotrequirestag TO tbl_league_slotenforcestag;

ALTER TABLE `tbl_league_slotenforcestag`
	ADD COLUMN `Status` VARCHAR(50) NOT NULL DEFAULT 'Required' AFTER `Tag`,
	ADD CONSTRAINT `FK_tbl_league_slotenforcestag_tbl_settings_tagstatus` FOREIGN KEY (`Status`) REFERENCES `tbl_settings_tagstatus` (`Status`) ON UPDATE NO ACTION ON DELETE NO ACTION;

ALTER TABLE `tbl_league_slotenforcestag`
    ALTER COLUMN `Status` DROP DEFAULT;

ALTER TABLE `tbl_league_slot`
	ADD COLUMN `SlotShortName` VARCHAR(36) NULL DEFAULT NULL AFTER `SlotName`,
	ADD COLUMN `SlotColor` CHAR(6) NULL DEFAULT NULL AFTER `SlotShortName`,
	ADD COLUMN `UsesCustomScores` BIT(1) NOT NULL DEFAULT 0 AFTER `SlotColor`,
	ADD COLUMN `DraftID` CHAR(36) NULL AFTER `UsesCustomScores`,
	ADD COLUMN `MustBeFilledBeforeDate` DATE NULL AFTER `DraftID`,
	ADD COLUMN `MustBeFilledAfterDate` DATE NULL AFTER `MustBeFilledBeforeDate`,
	ADD COLUMN `MustBeReleasedBeforeDate` DATE NULL AFTER `MustBeFilledAfterDate`,
	ADD COLUMN `MustBeReleasedAfterDate` DATE NULL AFTER `MustBeReleasedBeforeDate`,
	ADD CONSTRAINT `FK_tbl_league_slot_tbl_league_draft` FOREIGN KEY (`DraftID`) REFERENCES `tbl_league_draft` (`DraftID`) ON UPDATE NO ACTION ON DELETE NO ACTION;

ALTER TABLE `tbl_league_slot`
    ALTER COLUMN `UsesCustomScores` DROP DEFAULT;