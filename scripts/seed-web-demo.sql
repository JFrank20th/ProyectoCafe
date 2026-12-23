-- Seed idempotente de contenido de prueba para el esquema Web (pc-web / pc-api).
-- Uso (después de aplicar tools/sqlserver-migrate-current.sql):
--   sqlcmd -S <servidor> -d <base> -E -C -b -i scripts/seed-web-demo.sql
-- No versiona secretos ni datos personales reales. Se puede ejecutar varias veces.
SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRANSACTION;

IF NOT EXISTS (SELECT 1 FROM [Web].[AjustesSitio] WHERE [AjusteSitioId] = 1)
BEGIN
    INSERT INTO [Web].[AjustesSitio]
        ([AjusteSitioId], [TarifaEnvio], [UmbralEnvioGratis], [HabilitarRecogida],
         [ContactoEmail], [WhatsApp], [Telefono],
         [InstagramUrl], [FacebookUrl], [TikTokUrl],
         [TextoLegalPrivacidad], [TextoLegalTerminos], [TextoLegalEnvios],
         [SeoTituloGlobal], [SeoDescripcionGlobal])
    VALUES
        (1, 12000.00, 150000.00, 1,
         N'hola@grietacafe.example', N'3000000000', N'3000000000',
         N'https://instagram.com/grietacafe', NULL, NULL,
         N'Política de privacidad de demostración (Ley 1581 de 2012).',
         N'Términos y condiciones de demostración.',
         N'Envíos nacionales de demostración en Colombia.',
         N'Grieta Café — revista de una micro-tostaduría',
         N'Café de origen, historias y microlotes de la montaña.');
END;

DECLARE @ProductoId INT;
SELECT @ProductoId = [ProductoPublicoId]
FROM [Web].[ProductosPublicos]
WHERE [Slug] = N'cafe-huila-demo';

IF @ProductoId IS NULL
BEGIN
    INSERT INTO [Web].[ProductosPublicos]
        ([Slug], [Nombre], [TituloEditorial], [Resumen], [Historia], [NotasCata],
         [AlturaMsnm], [VariedadTexto], [Proceso], [Cosecha], [Tueste],
         [Finca], [Region], [ProductorPublico], [LoteCafeId],
         [Estado], [Destacado], [Orden], [SeoTitle], [SeoDescription])
    VALUES
        (N'cafe-huila-demo', N'Café Huila Demo', N'El filo de la montaña',
         N'Microlote de demostración con notas florales y dulces.',
         N'{"bloques":[{"tipo":"parrafo","texto":"Historia de ejemplo del microlote."}]}',
         N'Jazmín, panela, cítricos.',
         1750, N'Castillo', 1, N'2026', N'Medio',
         N'La Esperanza', N'Huila', N'Familia caficultora de ejemplo', NULL,
         2, 1, 1,
         N'Café Huila Demo | Grieta Café',
         N'Microlote de demostración de Grieta Café.');

    SET @ProductoId = SCOPE_IDENTITY();
END;

IF NOT EXISTS (
    SELECT 1 FROM [Web].[ProductosPublicoVariantes]
    WHERE [ProductoPublicoId] = @ProductoId
      AND [PresentacionGramos] = 250
      AND [Molienda] = 1
)
BEGIN
    INSERT INTO [Web].[ProductosPublicoVariantes]
        ([ProductoPublicoId], [PresentacionGramos], [Molienda], [Precio], [SKU], [Activo], [StockPublico])
    VALUES
        (@ProductoId, 250, 1, 42000.00, N'DEMO-HUILA-250-GRANO', 1, 20);
END;

IF NOT EXISTS (SELECT 1 FROM [Web].[ArticulosHistoria] WHERE [Slug] = N'historia-huila-demo')
BEGIN
    INSERT INTO [Web].[ArticulosHistoria]
        ([Slug], [Titulo], [Extracto], [Contenido], [ImagenPortadaId], [Categoria],
         [Tags], [Autor], [Estado], [Destacado], [PublicadoEn], [SeoTitle], [SeoDescription])
    VALUES
        (N'historia-huila-demo', N'Donde nace el café', N'Un relato de demostración sobre el origen.',
         N'[{"tipo":"parrafo","texto":"El café nace en la grieta de la montaña."},{"tipo":"cita","texto":"Cosechar a mano, secar con paciencia."},{"tipo":"datos","items":[{"etiqueta":"Altura","valor":"1750 msnm"},{"etiqueta":"Proceso","valor":"Lavado"}]}]',
         NULL, N'Origen',
         N'["origen","huila","demo"]', N'Equipo Grieta', 2, 1, SYSUTCDATETIME(),
         N'Donde nace el café | Grieta Café',
         N'Historia de demostración del origen del café.');
END;

COMMIT TRANSACTION;
