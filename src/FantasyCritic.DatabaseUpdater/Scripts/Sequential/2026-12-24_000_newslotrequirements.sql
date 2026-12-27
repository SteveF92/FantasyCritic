RENAME TABLE tbl_league_slotrequirestag TO tbl_league_slotenforcestag;

ALTER TABLE `tbl_league_slotenforcestag`
	ADD COLUMN `Status` VARCHAR(50) NOT NULL DEFAULT 'Required' AFTER `Tag`,
	ADD CONSTRAINT `FK_tbl_league_slotenforcestag_tbl_settings_tagstatus` FOREIGN KEY (`Status`) REFERENCES `tbl_settings_tagstatus` (`Status`) ON UPDATE NO ACTION ON DELETE NO ACTION;

ALTER TABLE `tbl_league_slotenforcestag`
    ALTER COLUMN `Status` DROP DEFAULT;

ALTER TABLE `tbl_league_slot`
	ADD COLUMN `SlotShortName` VARCHAR(6) NULL DEFAULT NULL AFTER `SlotName`,
	ADD COLUMN `SlotDescription` TEXT NULL DEFAULT NULL AFTER `SlotShortName`,
	ADD COLUMN `SlotColor` CHAR(6) NULL DEFAULT NULL AFTER `SlotDescription`,
	ADD COLUMN `UsesCustomScores` BIT(1) NOT NULL DEFAULT 0 AFTER `SlotColor`,
	ADD COLUMN `OpensStartingWithDraftID` CHAR(36) NULL AFTER `UsesCustomScores`,
	ADD COLUMN `CanBeFilledStartingOnDate` DATE NULL AFTER `OpensStartingWithDraftID`,
	ADD COLUMN `CannotBeFilledStartingOnDate` DATE NULL AFTER `CanBeFilledStartingOnDate`,
	ADD COLUMN `MustBeReleasedBeforeOrOnDate` DATE NULL AFTER `CannotBeFilledStartingOnDate`,
	ADD COLUMN `MustBeReleasedAfterOrOnDate` DATE NULL AFTER `MustBeReleasedBeforeOrOnDate`,
	ADD CONSTRAINT `FK_tbl_league_slot_tbl_league_draft` FOREIGN KEY (`OpensStartingWithDraftID`, `LeagueID`, `Year`) REFERENCES `tbl_league_draft` (`DraftID`, `LeagueID`, `Year`) ON UPDATE NO ACTION ON DELETE NO ACTION;

ALTER TABLE `tbl_league_slot`
    ALTER COLUMN `UsesCustomScores` DROP DEFAULT;

-- This field is added on top of normal or manual critic score points, if they exist. A game without a critic score can be given an exact amount of fantasy points,
-- or a game with a critic score can be given a "bonus" for any reason a league decides.
ALTER TABLE `tbl_league_publishergame`
	ADD COLUMN `ManualBonusFantasyPoints` DECIMAL(7,4) NULL DEFAULT NULL AFTER `ManualCriticScore`;

ALTER TABLE `tbl_league_formerpublishergame`
	ADD COLUMN `ManualBonusFantasyPoints` DECIMAL(7,4) NULL DEFAULT NULL AFTER `ManualCriticScore`;
