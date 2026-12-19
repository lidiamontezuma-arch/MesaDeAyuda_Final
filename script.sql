-- PROYECTO FINAL DE PROGRAMACION III
-- Sistema de Mesa de Ayuda
-- Gestor de base de datos: MySQL

CREATE DATABASE IF NOT EXISTS mesadeayudadb;
USE mesadeayudadb;

-- 1. TABLA CATEGORIAS

CREATE TABLE categorias (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    Nombre VARCHAR(100) NOT NULL
);

-- Carga inicial de categorias

INSERT INTO categorias (Nombre) VALUES
('Soporte Técnico'),
('Redes'),
('Software'),
('Hardware'),
('Acceso / Cuentas');

-- 2. TABLA TECNICOS

CREATE TABLE tecnicos (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    Nombre VARCHAR(100) NOT NULL,
    Especialidad VARCHAR(100) NOT NULL,
    Activo BOOLEAN NOT NULL DEFAULT TRUE
);

-- 3. TABLA TICKETS

CREATE TABLE tickets (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    Titulo VARCHAR(200) NOT NULL,
    Descripcion TEXT,
    CategoriaId INT,
    Estado VARCHAR(50) DEFAULT 'Abierto',
    FechaCreacion DATETIME DEFAULT CURRENT_TIMESTAMP,
    Prioridad VARCHAR(20) NOT NULL DEFAULT 'Media',
    TecnicoId INT NULL,
    FechaCierre DATETIME NULL,
    Resolucion TEXT NULL,

    CONSTRAINT FK_Tickets_Categorias
        FOREIGN KEY (CategoriaId) REFERENCES categorias(Id),

    CONSTRAINT FK_Tickets_Tecnicos
        FOREIGN KEY (TecnicoId) REFERENCES tecnicos(Id)
);

-- 4. TABLA COMENTARIOS

CREATE TABLE comentarios (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    TicketId INT NOT NULL,
    Comentario TEXT NOT NULL,
    FechaComentario DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,

    CONSTRAINT FK_Comentarios_Tickets
        FOREIGN KEY (TicketId) REFERENCES tickets(Id)
);

-- 5. TABLA HISTORIAL DE ESTADOS

CREATE TABLE historial_estados (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    TicketId INT NOT NULL,
    EstadoAnterior VARCHAR(50) NOT NULL,
    EstadoNuevo VARCHAR(50) NOT NULL,
    FechaCambio DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    Motivo TEXT NOT NULL,

    CONSTRAINT FK_Historial_Tickets
        FOREIGN KEY (TicketId) REFERENCES tickets(Id)
);

-- CONSULTAS DE VERIFICACION

SHOW TABLES;

DESCRIBE categorias;
DESCRIBE tecnicos;
DESCRIBE tickets;
DESCRIBE comentarios;
DESCRIBE historial_estados;

-- Verificacion de relaciones

SELECT
    TABLE_NAME,
    COLUMN_NAME,
    REFERENCED_TABLE_NAME,
    REFERENCED_COLUMN_NAME
FROM information_schema.KEY_COLUMN_USAGE
WHERE TABLE_SCHEMA = DATABASE()
AND REFERENCED_TABLE_NAME IS NOT NULL;

-- Consulta de registros

SELECT * FROM categorias;
SELECT * FROM tecnicos;
SELECT * FROM tickets;
SELECT * FROM comentarios;
SELECT * FROM historial_estados;

-- Estadisticas

SELECT COUNT(*) AS Total_Tickets FROM tickets;
SELECT COUNT(*) AS Total_Categorias FROM categorias;
SELECT COUNT(*) AS Total_Tecnicos FROM tecnicos;