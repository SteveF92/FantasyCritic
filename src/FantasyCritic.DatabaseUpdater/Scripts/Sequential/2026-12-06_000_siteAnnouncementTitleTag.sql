ALTER TABLE `tbl_meta_siteannouncements`
	ADD COLUMN `TitleTag` VARCHAR(255) NULL AFTER `Title`,
	ADD CONSTRAINT `FK_tbl_meta_siteannouncements_tbl_mastergame_tag` FOREIGN KEY (`TitleTag`) REFERENCES `tbl_mastergame_tag` (`Name`);
