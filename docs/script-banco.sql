CREATE TABLE IF NOT EXISTS `__EFMigrationsHistory` (
    `MigrationId` varchar(150) NOT NULL,
    `ProductVersion` varchar(32) NOT NULL,
    PRIMARY KEY (`MigrationId`)
);

START TRANSACTION;
IF NOT EXISTS(SELECT * FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261204195417_Inicial')
BEGIN
    CREATE TABLE `Servicos` (
        `Id` int NOT NULL AUTO_INCREMENT,
        `Nome` varchar(100) NOT NULL,
        `Descricao` varchar(500) NOT NULL,
        `Preco` decimal(10,2) NOT NULL,
        `DuracaoMinutos` int NOT NULL,
        `Ativo` tinyint(1) NOT NULL,
        PRIMARY KEY (`Id`)
    );
END;

IF NOT EXISTS(SELECT * FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261204195417_Inicial')
BEGIN
    CREATE TABLE `Usuarios` (
        `Id` int NOT NULL AUTO_INCREMENT,
        `Nome` varchar(100) NOT NULL,
        `Email` varchar(150) NOT NULL,
        `SenhaHash` varchar(255) NOT NULL,
        `Perfil` varchar(20) NOT NULL,
        PRIMARY KEY (`Id`)
    );
END;

IF NOT EXISTS(SELECT * FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261204195417_Inicial')
BEGIN
    CREATE TABLE `Veiculos` (
        `Id` int NOT NULL AUTO_INCREMENT,
        `Placa` varchar(7) NOT NULL,
        `Modelo` varchar(80) NOT NULL,
        `Ano` int NOT NULL,
        `Quilometragem` int NOT NULL,
        `UsuarioId` int NOT NULL,
        PRIMARY KEY (`Id`),
        CONSTRAINT `FK_Veiculos_Usuarios_UsuarioId` FOREIGN KEY (`UsuarioId`) REFERENCES `Usuarios` (`Id`) ON DELETE RESTRICT
    );
END;

IF NOT EXISTS(SELECT * FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261204195417_Inicial')
BEGIN
    CREATE TABLE `Agendamentos` (
        `Id` int NOT NULL AUTO_INCREMENT,
        `VeiculoId` int NOT NULL,
        `ServicoId` int NOT NULL,
        `DataHora` datetime(6) NOT NULL,
        `Status` varchar(20) NOT NULL,
        `Observacao` varchar(500) NULL,
        `CriadoEm` datetime(6) NOT NULL,
        `HorarioAtivo` datetime(6) AS (CASE WHEN `Status` <> 'Cancelado' THEN `DataHora` ELSE NULL END) NULL,
        PRIMARY KEY (`Id`),
        CONSTRAINT `FK_Agendamentos_Servicos_ServicoId` FOREIGN KEY (`ServicoId`) REFERENCES `Servicos` (`Id`) ON DELETE RESTRICT,
        CONSTRAINT `FK_Agendamentos_Veiculos_VeiculoId` FOREIGN KEY (`VeiculoId`) REFERENCES `Veiculos` (`Id`) ON DELETE RESTRICT
    );
END;

IF NOT EXISTS(SELECT * FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261204195417_Inicial')
BEGIN
    INSERT INTO `Servicos` (`Id`, `Ativo`, `Descricao`, `DuracaoMinutos`, `Nome`, `Preco`)
    VALUES (1, TRUE, 'Troca de óleo e filtro, inspeção de freios, suspensão e fluidos.', 120, 'Revisão de 10.000 km', 450.0);
    SELECT ROW_COUNT();

    INSERT INTO `Servicos` (`Id`, `Ativo`, `Descricao`, `DuracaoMinutos`, `Nome`, `Preco`)
    VALUES (2, TRUE, 'Troca de óleo do motor e filtro de óleo.', 60, 'Troca de óleo', 180.0);
    SELECT ROW_COUNT();

    INSERT INTO `Servicos` (`Id`, `Ativo`, `Descricao`, `DuracaoMinutos`, `Nome`, `Preco`)
    VALUES (3, TRUE, 'Alinhamento da direção e balanceamento das quatro rodas.', 60, 'Alinhamento e balanceamento', 160.0);
    SELECT ROW_COUNT();

    INSERT INTO `Servicos` (`Id`, `Ativo`, `Descricao`, `DuracaoMinutos`, `Nome`, `Preco`)
    VALUES (4, TRUE, 'Inspeção e troca de pastilhas e fluido de freio, se necessário.', 120, 'Revisão de freios', 320.0);
    SELECT ROW_COUNT();

END;

IF NOT EXISTS(SELECT * FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261204195417_Inicial')
BEGIN
    CREATE INDEX `IX_Agendamentos_DataHora` ON `Agendamentos` (`DataHora`);
END;

IF NOT EXISTS(SELECT * FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261204195417_Inicial')
BEGIN
    CREATE UNIQUE INDEX `IX_Agendamentos_HorarioAtivo` ON `Agendamentos` (`HorarioAtivo`);
END;

IF NOT EXISTS(SELECT * FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261204195417_Inicial')
BEGIN
    CREATE INDEX `IX_Agendamentos_ServicoId` ON `Agendamentos` (`ServicoId`);
END;

IF NOT EXISTS(SELECT * FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261204195417_Inicial')
BEGIN
    CREATE INDEX `IX_Agendamentos_VeiculoId` ON `Agendamentos` (`VeiculoId`);
END;

IF NOT EXISTS(SELECT * FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261204195417_Inicial')
BEGIN
    CREATE UNIQUE INDEX `IX_Usuarios_Email` ON `Usuarios` (`Email`);
END;

IF NOT EXISTS(SELECT * FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261204195417_Inicial')
BEGIN
    CREATE UNIQUE INDEX `IX_Veiculos_Placa` ON `Veiculos` (`Placa`);
END;

IF NOT EXISTS(SELECT * FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261204195417_Inicial')
BEGIN
    CREATE INDEX `IX_Veiculos_UsuarioId` ON `Veiculos` (`UsuarioId`);
END;

IF NOT EXISTS(SELECT * FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261204195417_Inicial')
BEGIN
    INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`)
    VALUES ('20261204195417_Inicial', '10.0.15');
END;

COMMIT;

