# Prompt 03 — Storage `storagecoffedev`, identidad y alertas

**Fase:** 2 (parte A) · **Depende de:** Prompt 02.

```text
Trabajas en C:\ProyectoCafe (monorepo, rama actual ya actualizada). Lee DOCS/PLAN-PC-WEB.md completo, en especial §1 (Almacenamiento), §3.3, §5 (Imágenes) y los tres primeros ítems de Fase 2.

Objetivo: preparar `storagecoffedev` y sus controles de costo/seguridad para `web-media`, sin implementar todavía el backend.

Haz lo siguiente:
1. Crea un script idempotente y documentado en `scripts/` para recrear `storagecoffedev` con configuración mínima: `StorageV2`, `Standard_LRS`, tier `Hot`, sin replicación adicional, sin versionado/snapshots/soft-delete no acotado; `AllowBlobPublicAccess` a nivel de cuenta solo para permitir `publicAccess: Blob` en el contenedor `web-media` (lectura pública anónima, sin listado; resto de contenedores privados).
2. Configura lifecycle para limpiar blobs huérfanos y variantes antiguas, con documentación de reglas y límites.
3. Asigna identidad administrada de sistema a `pc-api` y el rol `Storage Blob Data Contributor` acotado al contenedor `web-media`; documenta el permiso requerido para crear la asignación. Sin Key Vault, sin clave de cuenta, sin `storage-connection-string`, sin `AllowSharedKeyAccess`. Fallback SAS solo documentado como pendiente de aprobación.
4. Configura o documenta alertas de capacidad, transacciones y egress de Storage y presupuesto; verifica en Cost Management que el único recurso con costo potencial sea `storagecoffedev` y que no queden habilitados Defender for Storage, diagnostic settings, static website, CDN/Front Door, private endpoints ni otras features de pago.
5. Actualiza `DOCS/ENV.md` y `DOCS/DESPLIEGUE-AZURE.md` con la excepción de Storage y sus controles.

Restricciones: no crees recursos de pago ni identidades/roles adicionales; no hagas commit, no cambies de rama ni hagas push.

Si la sesión no tiene credenciales/permisos de Azure, no inventes ejecuciones: entrega el script idempotente y los comandos exactos en `DOCS/WEB/`, y repórtalo como bloqueo. Verifica la sintaxis del script y revisa el inventario/costos si hay acceso. Marca solo los ítems de Fase 2 que realmente completaste.
```
