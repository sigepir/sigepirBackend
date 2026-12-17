# Contratos Técnicos y Brechas de Fuentes Externas — SSCPI (PNSR / MVCS)

Documento técnico dirigido a **OTI-MVCS / Equipo SSP / MEF-SSI / Contraloría (INFOBRAS) / OECE (SEACE)** con la especificación exacta de los contratos JSON y configuración productiva requerida para poblar las fuentes hoy vacías o parciales en `BD_SSCPI`.

---

## 1. Presupuesto SIAF Completo (`SSI_MEF` → `[Ext].[CacheMefPresupuestos]`)

- **Situación actual:** SSP `tipo=2` entrega `PIA`, `PIM` y `Devengado`, pero deja `Certificado = 0`, `Comprometido = 0` y `Girado = 0`. El adaptador `MefPublicDataClient` (`MefAndPublicDataAdapters.cs`) requiere configurar `ExternalApis:MefCkanGastoResourceId` o migrar a `ofi5.mef.gob.pe/invierteWS/Dashboard/traeDevengSSI`.
- **Configuración productiva requerida (`appsettings.Production.json` / Secrets Manager):**
  - `ExternalApis:MefDatosAbiertosUrl`: `https://api.datosabiertos.mef.gob.pe/`
  - `ExternalApis:MefCkanGastoResourceId`: `<GUID recurso SIAF Gasto Diario año vigente>` (o carga CSV masiva vía `POST /api/v1/sincronizacion/SSI_MEF/ejecutar`).
  - **Alternativa recomendada (validada en PoC sin timeout):** `POST https://ofi5.mef.gob.pe/invierteWS/Dashboard/traeDevengSSI` (`id={cui}&tipo=DEV2|FINAN|MES`).
- **Contrato JSON requerido por CUI / Año / Mes:**
```json
{
  "cui": "2410777",
  "anio": 2026,
  "mes": 0,
  "pia": 113542.00,
  "pim": 1044095.00,
  "certificado": 1044094.35,
  "comprometido": 1044094.35,
  "devengado": 1008397.92,
  "girado": 1008397.92,
  "estadoSsi": "ACTIVO",
  "fechaCorte": "2026-12-15"
}
```
- **Frecuencia:** Batch nocturno diario sobre la cartera activa (`~511` CUIs).

---

## 2. Curva S Oficial (`ICurvaSOficialClient` → `[Ext].[CacheCurvaSOficiales]`)

- **Puerto implementado:** `ICurvaSOficialClient` / `CurvaSOficialAdapter` (`PNSR.SGPI.Infrastructure/ExternalServices/ExternalSourceAdapters.cs`).
- **Situación actual:** SSP `tipo=4` solo entrega el punto actual de avance físico, sin serie histórica ni programada mensual.
- **Contrato JSON requerido (`GET /api/v1/pnsr/curva-s?cui={cui}` o feed F12-B/INFOBRAS):**
```json
{
  "cui": "2410777",
  "fuente": "SSP",
  "fechaCorte": "2026-12-15",
  "puntos": [
    {
      "fechaPunto": "2026-09-30",
      "programadoPct": 42.50,
      "fisicoPct": 38.20,
      "financieroPct": 35.10
    }
  ]
}
```
- **Llave de negocio:** `(Cui, FechaPunto, FuenteId)` — **Frecuencia:** Semanal / mensual.

---

## 3. Valorizaciones de Obra (`IValorizacionesExternasClient` → `[App].[Valorizaciones]`)

- **Puerto implementado:** `IValorizacionesExternasClient` / `SspValorizacionesAdapter`.
- **Situación actual:** SSP `tipo=8` devuelve arreglo vacío `[]`.
- **Contrato JSON requerido (`GET /api/v1/pnsr/monitoreo?tipo=8&idProyecto={id}`):**
```json
{
  "idProyecto": 26695,
  "codigoUnificado": "2410777",
  "numeroValorizacion": "VAL-04",
  "periodo": "2026-10",
  "monto": 245890.50,
  "estado": "Pagada",
  "fechaPago": "2026-11-12"
}
```
- **Llave de negocio:** `(ProyectoGestionId, NumeroValorizacion)` — **Frecuencia:** Semanal.

---

## 4. Obras Paralizadas / Destrabe (`IDestrabeFuenteExterna` → `[App].[DestrabeFichas]`)

- **Puerto implementado:** `IDestrabeFuenteExterna` / `DestrabeFuenteExternaAdapter` (conectado a `ofi5.mef.gob.pe/invierte/paraliza/traeListaParalizaPublico` y listo para switch a SSP/INFOBRAS oficial).
- **Situación actual:** La gestión se alimenta mediante ficha manual y carga Excel VMCS (`POST /api/v1/destrabe/cargas`).
- **Contrato JSON requerido (SSP / INFOBRAS Ley 31589):**
```json
{
  "cui": "2410777",
  "codigoInfobras": "559136",
  "estadoObra": "Paralizada",
  "subEstado": "Permanente",
  "causalParalizacion": "Incumplimiento contractual",
  "fechaParalizacion": "2026-06-15",
  "avanceFisicoPct": 48.50,
  "entidadResponsable": "PNSR"
}
```
- **Frecuencia:** Diaria (nocturna) + actualización bajo demanda.

---

## 5. Procesos de Selección de Saldos de Obra (`ISeaceClient` / `SeaceOcdsClient`)

- **Puerto implementado:** `ISeaceClient` (`ExternalApis:SeaceUrl`).
- **Situación actual:** El API público OCDS (`/api/v1/records?q={cui}`) no indexa por `CUI`. Se requiere convenio/endpoint indexado por `CUI`+`SNIP` (o uso del DWH MEF-SEACE `traeContratoSeaceDWH`).
- **Contrato JSON requerido:**
```json
{
  "cui": "2410777",
  "codigoSnip": "299025",
  "nomenclatura": "LP-SM-12-2026-PNSR-1",
  "estadoProceso": "Convocado",
  "codigoContrato": "CTR-045-2026-PNSR",
  "ejecutor": "CONSORCIO SANEAMIENTO RURAL",
  "rucEjecutor": "20601234567",
  "montoContratado": 3450000.00,
  "fechaInicio": "2026-10-01",
  "fechaTermino": "2027-06-30",
  "urlContrato": "https://prod2.seace.gob.pe/..."
}
```
- **Frecuencia:** Semanal / bajo demanda por CUI marcado con `EsSaldoObra = 'S'`.
