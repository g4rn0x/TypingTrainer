-- ============================================================================

USE [master];
GO

IF EXISTS (SELECT name FROM sys.databases WHERE name = N'TypingTrainerDb')
BEGIN
    ALTER DATABASE [TypingTrainerDb] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE [TypingTrainerDb];
    PRINT 'Существующая база данных TypingTrainerDb успешно удалена.';
END
GO

CREATE DATABASE [TypingTrainerDb]
COLLATE Cyrillic_General_CI_AS;
GO

PRINT 'База данных TypingTrainerDb успешно создана.';
GO

ALTER DATABASE [TypingTrainerDb] SET RECOVERY SIMPLE;
ALTER DATABASE [TypingTrainerDb] SET AUTO_UPDATE_STATISTICS ON;
ALTER DATABASE [TypingTrainerDb] SET READ_COMMITTED_SNAPSHOT ON;
GO

USE [TypingTrainerDb];
GO

PRINT 'Контекст переключен на базу данных TypingTrainerDb.';
GO
