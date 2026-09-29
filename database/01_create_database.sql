-- ============================================================================
-- Скрипт 01: Создание базы данных TypingTrainerDb
-- Курсовой проект по дисциплине «Системы управления базами данных»
-- Тема: «Автоматизированная информационная система расчёта скорости набора текста»
-- Автор: Колесник В. А., группа 420604
-- ============================================================================

USE [master];
GO

-- Проверка существования базы данных и пересоздание при необходимости
IF EXISTS (SELECT name FROM sys.databases WHERE name = N'TypingTrainerDb')
BEGIN
    ALTER DATABASE [TypingTrainerDb] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE [TypingTrainerDb];
    PRINT 'Существующая база данных TypingTrainerDb успешно удалена.';
END
GO

-- Создание базы данных с кодировкой Cyrillic_General_CI_AS для корректной работы с русским и английским текстом
CREATE DATABASE [TypingTrainerDb]
COLLATE Cyrillic_General_CI_AS;
GO

PRINT 'База данных TypingTrainerDb успешно создана.';
GO

-- Настройка параметров базы данных
ALTER DATABASE [TypingTrainerDb] SET RECOVERY SIMPLE;
ALTER DATABASE [TypingTrainerDb] SET AUTO_UPDATE_STATISTICS ON;
ALTER DATABASE [TypingTrainerDb] SET READ_COMMITTED_SNAPSHOT ON;
GO

USE [TypingTrainerDb];
GO

PRINT 'Контекст переключен на базу данных TypingTrainerDb.';
GO
