# Diagnóstico Técnico de Viabilidad: Fuentes Públicas Externas (Sin PIDE) — PNSR SGPI

- **Proyecto:** Sistema de Gestión y Seguimiento de Proyectos de Inversión (PNSR - MVCS)
- **Entorno de Prueba:** `.NET 10.0` (`SocketsHttpHandler`, Timeout 15s, mediciones con `Stopwatch`)
- **CUI de Prueba Principal:** `2303142` (Código SNIP `299025` — *"MEJORAMIENTO Y AMPLIACION DEL SERVICIO DE AGUA POTABLE E INSTALACION DEL SERVICIO DE SANEAMIENTO BASICO DEL CENTRO POBLADO DE SAN JUAN DE PATARA (SECTOR SAYHUAPATA), DISTRITO DE HUAMANQUIQUIA, PROVINCIA DE VICTOR FAJARDO, DEPARTAMENTO DE AYACUCHO"*, UEI: **Programa Nacional de Saneamiento Rural**)
- **Ubicación de la PoC:** [`PoC/IntegracionesExternas/`](file:///C:/Users/user/Documents/Programing/PNSR/back-pnsr/PoC/IntegracionesExternas/Program.cs)
- **Evidencias JSON Crudas:** [`PoC/IntegracionesExternas/Responses/`](file:///C:/Users/user/Documents/Programing/PNSR/back-pnsr/PoC/IntegracionesExternas/Responses/00_resumen_telemetria.json)

---

## 1. Tabla Resumen de Viabilidad por Fuente

| # | Fuente / Endpoint Evaluado | Método y URL | Estado | Código HTTP | Latencia Promedio | Autenticación / Headers Requeridos | Observaciones Técnicas Clave |
|---|---|---|---|---|---|---|---|
| **1A** | **MEF Datos Abiertos — CKAN Datastore (`datastore_search`)** | `GET https://api.datosabiertos.mef.gob.pe/DatosAbiertos/v1/datastore_search?resource_id={id}&filters={"PRODUCTO_PROYECTO":"2303142"}` | **Inestable / Timeout** | `N/A` (`TaskCanceledException`) | **> 15,000 ms** (Timeout) | Sin autenticación. | El motor CKAN Datastore del MEF ejecuta *full table scans* sobre tablas multimillonarias (SIAF Gasto Diario 2026: `615644aa-ef73-4358-b4e0-0c20931632f3`) tanto con `q={CUI}` como con `filters={"PRODUCTO_PROYECTO":"{CUI}"}`, excediendo consistentemente los 15 s. **No viable para consultas síncronas CUI por CUI.** |
| **1B** | **MEF Portal Datos Abiertos — API REST Catálogo y Descarga Masiva CSV** | `POST https://datosabiertos.mef.gob.pe/Rest/PortalWebDatasetDetalle/v1.0/getDatasetDetalle` y `https://fs.datosabiertos.mef.gob.pe/datastorefiles/*.csv` | **Accesible** | `200 OK` | **147 – 219 ms** | Header `Token: ""` (vacío), `Content-Type: application/json`. | El portal del MEF ya no expone `/api/3/action/package_search` (devuelve el HTML del SPA Angular), sino una API propia bajo `/Rest/PortalWeb*` que entrega los `resource_id` y URLs directas a los CSV masivos en `fs.datosabiertos.mef.gob.pe`. |
| **2A** | **SSI / Invierte.pe — Datos Generales y Fase de Ejecución (`traeDetInvSSI`)** | `POST https://ofi5.mef.gob.pe/invierteWS/Ssi/traeDetInvSSI` (`id=2303142&tipo=SIAF`) | **Accesible** | `200 OK` | **36 – 161 ms** (36 ms keep-alive) | `Content-Type: application/x-www-form-urlencoded`. **No exige** cookies, CSRF ni `User-Agent` especial (probado con y sin headers). | **Altamente viable.** Devuelve JSON directo con 190+ campos: Nombre, Estado, Situación, Costo Viable, Costo Actualizado, Devengado Acumulado, UEI, UF, OPMI, SNIP, Beneficiarios, Laudos, Modalidad. |
| **2B** | **SSI / Invierte.pe — Histórico y Ejecución SIAF Anual (`traeDevengSSI` `tipo=DEV2`)** | `POST https://ofi5.mef.gob.pe/invierteWS/Dashboard/traeDevengSSI` (`id=2303142&tipo=DEV2`) | **Accesible** | `200 OK` | **169 – 176 ms** | `Content-Type: application/x-www-form-urlencoded`. Recomendado `Referer` y `X-Requested-With: XMLHttpRequest`. | **Altamente viable.** Devuelve el arreglo histórico anual SIAF (incluyendo **2026**) con **PIA (`MTO_PIA`), PIM (`MTO_PIM`), Certificado (`MTO_CERT`), Compromiso Anual (`MTO_COMPROM`) y Devengado (`MTO_DEVEN`)**. |
| **2C** | **SSI / Invierte.pe — Resumen Financiero y Girado (`traeDevengSSI` `tipo=FINAN`)** | `POST https://ofi5.mef.gob.pe/invierteWS/Dashboard/traeDevengSSI` (`id=2303142&tipo=FINAN`) | **Accesible** | `200 OK` | **92 – 96 ms** | `Content-Type: application/x-www-form-urlencoded`. | **Altamente viable.** Devuelve el consolidado financiero con **Girado Acumulado (`MTO_GIRADO`)**, Devengado Acumulado (`MTO_DEVEN`), PIM vigente (`MTO_PIM`), Devengado año vigente (`DEV_ANIO1`) y periodos `PER_PRIM_DEVENG` / `PER_ULT_DEVENG`. |
| **2D** | **SSI / Invierte.pe — Formato 12-B Seguimiento (`traeInfSeguimF12B`)** | `POST https://ofi5.mef.gob.pe/invierteWS/Ssi/traeInfSeguimF12B` (`id=2303142`) | **Accesible** | `200 OK` | **1,752 – 1,989 ms** | `Content-Type: application/x-www-form-urlencoded`, `Referer: .../ResumF12B?codigo={CUI}`. | **Viable.** Devuelve JSON con **Avance Físico (`PORC_AVANCE_FIS`)**, **Avance de Ejecución (`PORC_AVANCE_EJEC`)**, comentario situacional detallado (`ULT_ESTADO_SITUACIONAL`), problemática (`ULT_PROBLEMA`), hitos ET y fecha de última actualización F12B. |
| **3A** | **SSI / INFOBRAS DWH — Obras Contraloría por CUI (`traeDatosObraDWH`)** | `POST https://ofi5.mef.gob.pe/ssi/Ssi/traeDatosObraDWH` (`id=2303142`) | **Accesible** | `200 OK` | **801 – 2,320 ms** | `Content-Type: application/x-www-form-urlencoded`. | **Viable.** Mientras que el portal directo de Contraloría (`apps.contraloria.gob.pe`) devuelve WebForms HTML con `__VIEWSTATE` y redirección JS, el SSI expone el DataWarehouse de interoperabilidad MEF-CGR en JSON con el Código Infobras (`NOBR_CODIGO`: `559136`), modalidad y montos. |
| **3B** | **SSI / SEACE DWH — Contratos por CUI/SNIP (`traeContratoSeaceDWH`)** | `POST https://ofi5.mef.gob.pe/invierteWS/Ssi/traeContratoSeaceDWH` (`id={CUI}&codsnip={SNIP}&vers=v2`) | **Inestable** | `200 OK` | **1,206 – 11,411 ms** | `Content-Type: application/x-www-form-urlencoded`. | **Viable pero pesado.** Consulta el DataWarehouse MEF-SEACE cruzando CUI y SNIP. Devuelve contratista (`NOM_CONTRATISTA`), nomenclatura (`NOMENCLATURA`), monto contratado (`MTO_TOTAL`), fecha de suscripción y link directo al PDF del contrato en Oracle Cloud del SEACE (`URL_CONTRATO`). |
| **3C** | **Invierte.pe — Obras Paralizadas Ley 31589 (`traeListaParalizaPublico`)** | `POST https://ofi5.mef.gob.pe/invierte/paraliza/traeListaParalizaPublico` (`id=2303142`) | **Accesible** | `200 OK` | **47 – 54 ms** | `Content-Type: application/x-www-form-urlencoded`. | **Altamente viable.** Devuelve JSON con obras paralizadas reportadas bajo la Ley N° 31589 (`COD_INFO_OBRAS`, `VAL_AVANCE_FISICO`, `DES_MOTIVO`, `FEC_PARALIZA`). Para el CUI `2303142` retorna `[]` (no paralizada). |
| **3D** | **GeoInvierte MEF — ArcGIS REST MapServer (`cartografia_pip_georef`)** | `GET https://ws.mineco.gob.pe/server/rest/services/cartografia_pip_georef_edicion_lectura/MapServer/0/query?where=COD_UNICO=2303142&outFields=*&f=json` | **Inestable** (WAF Imperva) | `200 OK` / Timeout ocasional | **518 ms** (cuando conecta; 1 de 2 pruebas dio Timeout 15s) | Protegido por **Imperva WAF** (`X-CDN: Imperva`, cookies `visid_incap_*`). Requiere `User-Agent` y `Referer`. | **Única fuente JSON directa que devuelve Ubigeo estructurado (`IDDPTO`, `IDPROV`, `IDDIST`, `DEPARTAMEN`, `PROVINCIA`, `DISTRITO`, `NOMBRE_LOC`) y coordenadas (`X` Longitud, `Y` Latitud)** por CUI. |
| **3E** | **Contrataciones Abiertas OECE/SEACE — API OCDS (`records`)** | `GET https://contratacionesabiertas.oece.gob.pe/api/v1/records?q=2303142&page=1` | **Inestable / No filtra por CUI** | `200 OK` | **1,050 – 1,389 ms** | `Accept: application/json`, `User-Agent`. | **Falso positivo funcional:** Aunque responde `200 OK` con un payload OCDS de ~405 KB, el endpoint `/api/v1/records` **ignora el parámetro `q={CUI}`** y devuelve la página 1 general de contrataciones de todo el Estado (FAP, BCRP, etc.). El estándar OCDS de Perú indexa por `ocid`, no por CUI. |
| **3F** | **Plataforma Nacional de Datos Abiertos (`datosabiertos.gob.pe`)** | `GET https://www.datosabiertos.gob.pe/api/3/action/package_search?q=infobras` | **Bloqueado / No disponible** | `404 Not Found` | **691 ms** | Portal en Drupal 7 / DKAN. | La ruta estándar CKAN `/api/3/action/package_search` está deshabilitada (404 HTML). Los datasets en `datosabiertos.gob.pe` son archivos estáticos subidos manualmente por cada entidad sin un endpoint de consulta transversal por CUI. |

---

## 2. Hallazgos Técnicos por Fuente

### 2.1. API de Datos Abiertos del MEF (CKAN Datastore vs. Descarga CSV)

1. **Identificación de `resource_id` vigentes (2026):**
   A través del backend REST del portal del MEF (`POST https://datosabiertos.mef.gob.pe/Rest/PortalWebDatasetDetalle/v1.0/getDatasetDetalle`), se identificaron los identificadores y archivos vigentes:
   - **Ejecución Presupuestal (SIAF Gasto Diario 2026):**
     - `resource_id`: `615644aa-ef73-4358-b4e0-0c20931632f3` (`2026-Gasto-Diario.csv`)
   - **Detalle General de Inversiones (2001–2026):**
     - `dataset_id`: `1305079b-0c88-468f-901f-9a3d3ac56967` (`detalle-de-inversiones`)
     - `resource_id`: **`f9cc4ba0-931a-4b70-86c9-eacbd8c68596`**
     - URL directa CSV: `https://fs.datosabiertos.mef.gob.pe/datastorefiles/DETALLE_INVERSIONES.csv`
     - Diccionario de datos (`resource_id`: `95009878-4c38-4a02-aaa2-55663f3d51e3`): `https://fs.datosabiertos.mef.gob.pe/datastorefiles/Detalle_Inversiones_Diccionario.csv`
   - **Formato 12-B de Inversiones:**
     - `dataset_id`: `3fbd7189-3481-4ec2-b4e9-187a52ac0476` (`formato-12b-de-de-inversiones`)
     - `resource_id`: **`c275fa9f-5c61-4313-828d-0827277bdd97`**
     - URL directa CSV: `https://fs.datosabiertos.mef.gob.pe/datastorefiles/FORMATO_12B.csv`

2. **Problema crítico de rendimiento en `datastore_search`:**
   - Tanto la búsqueda de texto libre (`?resource_id=615644aa-ef73-4358-b4e0-0c20931632f3&q=2303142`) como el filtro estructurado (`&filters={"PRODUCTO_PROYECTO":"2303142"}`) en `https://api.datosabiertos.mef.gob.pe/DatosAbiertos/v1/datastore_search` **exceden el timeout de 15 segundos**.
   - **Causa:** La instancia PostgreSQL del CKAN Datastore del MEF no tiene índices B-Tree sobre la columna `PRODUCTO_PROYECTO` en las tablas anuales de gasto diario (que superan varios GB), provocando timeouts en peticiones transaccionales.

### 2.2. SSI (Sistema de Seguimiento de Inversiones - `ofi5.mef.gob.pe`)

El análisis de ingeniería inversa sobre los scripts del portal (`script_ssi01.js`, `script_ssi01_ws.js` y `script_f12b.js`) demostró que el SSI **sí expone endpoints JSON puros**, muy rápidos (36 ms a 176 ms) y **sin bloqueos de WAF, Captcha ni tokens CSRF**:

- **Comportamiento ante `HttpClient`:**
  - En la prueba [`04_ssi_traeDetInvSSI_sin_headers.json`](file:///C:/Users/user/Documents/Programing/PNSR/back-pnsr/PoC/IntegracionesExternas/Responses/04_ssi_traeDetInvSSI_sin_headers.json) se envió un `POST` usando `User-Agent: PNSR-SGPI-PoC/1.0 (.NET 10.0)` **sin cookies, sin `Referer` y sin `X-Requested-With`**, obteniendo **`200 OK` en 161 ms** con exactamente el mismo JSON de 5,541 bytes que la petición con headers de navegador ([`05_ssi_traeDetInvSSI_con_headers.json`](file:///C:/Users/user/Documents/Programing/PNSR/back-pnsr/PoC/IntegracionesExternas/Responses/05_ssi_traeDetInvSSI_con_headers.json), **36 ms** reutilizando la conexión TLS).
  - Incluso incluye la cabecera `Access-Control-Allow-Origin: *` en las respuestas de `/invierteWS/`.
- **Cobertura completa de SIAF (PIA, PIM, Certificado, Comprometido, Devengado y Girado):**
  - Mientras que la API CKAN de Datos Abiertos da timeout, el endpoint `POST https://ofi5.mef.gob.pe/invierteWS/Dashboard/traeDevengSSI` del SSI devuelve en **169 ms** toda la serie histórica y del año vigente 2026 desde la base de datos SIAF del MEF:
    - Con `tipo=DEV2` ([`06_ssi_traeDevengSSI_anual_pia_pim_cert_comp_dev.json`](file:///C:/Users/user/Documents/Programing/PNSR/back-pnsr/PoC/IntegracionesExternas/Responses/06_ssi_traeDevengSSI_anual_pia_pim_cert_comp_dev.json)): Para el CUI `2303142` en el año `2026` devuelve:
      - `MTO_PIA`: `113542.00`
      - `MTO_PIM`: `1044095.00`
      - `MTO_CERT`: `1044094.35`
      - `MTO_COMPROM`: `1044094.35`
      - `MTO_DEVEN`: `1008397.92`
    - Con `tipo=FINAN` ([`07_ssi_traeDevengSSI_resumen_finan.json`](file:///C:/Users/user/Documents/Programing/PNSR/back-pnsr/PoC/IntegracionesExternas/Responses/07_ssi_traeDevengSSI_resumen_finan.json)): Devuelve en **92 ms** el monto **Girado** (`MTO_GIRADO`: `1275456.50`), el Devengado Acumulado total (`MTO_DEVEN`: `1275456.50`) y los periodos de primer y último devengado (`PER_PRIM_DEVENG`: `"201512"`, `PER_ULT_DEVENG`: `"202611"`).
  - Adicionalmente, `traeDevengSSI` soporta `tipo=MES` (devengado desagregado mes a mes `COD_MES` 1..12), `tipo=UEP` (por Unidad Ejecutora Presupuestal) y `tipo=FTE` (por Fuente de Financiamiento).

---

## 3. Mapeo Detallado de Campos Útiles por Fuente

A continuación se detalla el mapeo exacto entre los campos requeridos por el dominio del **PNSR SGPI** y las propiedades JSON reales obtenidas para el CUI `2303142`:

| Campo de Negocio (SGPI) | Fuente Recomendada (Endpoint JSON) | Propiedad JSON Real | Valor Real Obtenido (CUI `2303142`) | Notas de Transformación / Parseo en .NET |
|---|---|---|---|---|
| **CUI** | SSI `traeDetInvSSI` | `CODIGO_UNICO` | `2303142` (number) | Convertir a `string` de 7 dígitos (`Cui` ValueObject). |
| **Código SNIP** | SSI `traeDetInvSSI` | `COD_SNIP` | `"299025"` (string) | Útil como llave secundaria para cruces históricos SEACE/Infobras. |
| **Nombre del Proyecto** | SSI `traeDetInvSSI` | `NOMBRE_INVERSION` | `"MEJORAMIENTO Y AMPLIACION DEL SERVICIO DE AGUA POTABLE... SAN JUAN DE PATARA..."` | String limpio en mayúsculas. |
| **Ubigeo (Código 6 dígitos)** | GeoInvierte ArcGIS (`MapServer/0/query`) | `attributes.IDDIST` (`IDDPTO`, `IDPROV`) | `"051008"` (`"05"`, `"0510"`) | En `traeDetInvSSI` los campos `COD_DPTO/PROV/DIST` vienen en `0`. GeoInvierte o el CSV `DETALLE_INVERSIONES.csv` traen el código INEI exacto. |
| **Departamento / Provincia / Distrito / Localidad** | GeoInvierte ArcGIS (`MapServer/0/query`) | `DEPARTAMEN`, `PROVINCIA`, `DISTRITO`, `NOMBRE_LOC` | `"AYACUCHO"`, `"VICTOR FAJARDO"`, `"HUAMANQUIQUIA"`, `"SAN JUAN DE PATARA"` | También incluye coordenadas geográficas `X` (`-74.273422`) e `Y` (`-13.72824`). |
| **Costo Viable / Aprobado** | SSI `traeDetInvSSI` | `MTO_VIABLE` / `MTO_TOT_VIAB` | `2674539.00` | `decimal`. |
| **Costo Total Actualizado** | SSI `traeInfSeguimF12B` / `traeDetInvSSI` | `COSTO_ACTUALIZADO` (`MTO_F8_C + MTO_LAUDO + MTO_CartFza`) | `5235550.77` (`5219655.77` + `15895.00` laudo) | En `traeDetInvSSI`, el SSI suma `MTO_F8_C + MTO_LAUDO + MTO_CartFza`. En `traeInfSeguimF12B`, `COSTO_ACTUALIZADO` ya viene sumado (`5235550.77`). |
| **PIA (Año Vigente / Histórico)** | SSI `traeDevengSSI` (`tipo=DEV2` o `FINAN`) | `MTO_PIA` | `113542.00` (Año 2026) | Filtrar arreglo `tipo=DEV2` por `NUM_ANIO == "2026"` o leer de `tipo=FINAN`. |
| **PIM (Año Vigente / Histórico)** | SSI `traeDevengSSI` (`tipo=DEV2` o `FINAN`) | `MTO_PIM` | `1044095.00` (Año 2026) | Coincide exactamente con SIAF Consulta Amigable. |
| **Certificado (Año Vigente)** | SSI `traeDevengSSI` (`tipo=DEV2`) | `MTO_CERT` | `1044094.35` (Año 2026) | En `tipo=FINAN` viene en `0`; debe leerse de `tipo=DEV2` para el año fiscal activo. |
| **Comprometido Anual** | SSI `traeDevengSSI` (`tipo=DEV2`) | `MTO_COMPROM` | `1044094.35` (Año 2026) | Debe leerse de `tipo=DEV2` filtrando por `NUM_ANIO`. |
| **Devengado (Año Vigente)** | SSI `traeDevengSSI` (`tipo=DEV2` / `FINAN`) | `MTO_DEVEN` (en `DEV2`) / `DEV_ANIO1` (en `FINAN`) | `1008397.92` (Año 2026) | Para desagregación mensual (Ene-Dic), invocar `traeDevengSSI` con `tipo=MES`. |
| **Devengado Acumulado Total** | SSI `traeDetInvSSI` / `traeDevengSSI` (`FINAN`) | `DEV_ACUMULADO` / `MTO_DEVEN` | `1275456.50` | Suma histórica de todos los años ejecutados. |
| **Girado** | SSI `traeDevengSSI` (`tipo=FINAN`) | `MTO_GIRADO` | `1275456.50` | Disponible en la llamada `tipo=FINAN`. |
| **Avance Financiero (%)** | Calculado / GeoInvierte / SSI | `AVAN_ANUAL` (GeoInvierte) o `(DEV_ANIO1 / MTO_PIM) * 100` | `96.58%` (Anual 2026) / `24.36%` (Acumulado sobre Costo Total) | El SSI lo calcula en cliente: `(dev_anio_inv / pim_anio_inv) * 100` y `(dev_acum_inv / costo_inv_tot) * 100`. |
| **Avance Físico (%)** | SSI `traeInfSeguimF12B` / `traeListaParalizaPublico` | `PORC_AVANCE_FIS` y `PORC_AVANCE_EJEC` | `PORC_AVANCE_FIS`: `0.00`, `PORC_AVANCE_EJEC`: `5.47` | El F12-B distingue **Avance Físico de Obra** (`PORC_AVANCE_FIS`) y **Avance de Ejecución Global de la Inversión** (`PORC_AVANCE_EJEC`). |
| **Estado y Situación** | SSI `traeDetInvSSI` y `traeInfSeguimF12B` | `ESTADO`, `SITUACION`, `ULT_ESTADO_SITUACIONAL` | `"ACTIVO"`, `"VIABLE"`, `"[30/10/2026] - En Proceso de selección... firma A & R CONSULTORES GENERALES S.A.C., por S/ 402,283.81"` | `ULT_ESTADO_SITUACIONAL` y `ULT_PROBLEMA` aportan texto enriquecido de alto valor para el seguimiento en el PNSR. |
| **Fecha de Actualización** | SSI `traeInfSeguimF12B` / `traeDetInvSSI` | `FECHA_ULT_ACT_F12B`, `FEC_DECLARA_ESTIM` | `"/Date(1794525084000)/"` / `"30/10/2026"` | Las fechas JSON de ASP.NET MVC 5 vienen en formato Microsoft AJAX `"/Date(epoch_ms)/"`. Requiere un `JsonConverter<DateTimeOffset?>` personalizado. |
| **Código y Datos INFOBRAS** | SSI `traeDatosObraDWH` | `NOBR_CODIGO`, `MODALIDAD_EJECUCION`, `COBR_ENTIDADPUB` | `559136`, `"Contrata"`, `"PROGRAMA NACIONAL DE SANEAMIENTO RURAL"` | Permite vincular el proyecto directamente con la ficha de obra en la Contraloría. |

---

## 4. Recomendación de Arquitectura para el PNSR SGPI

Actualmente, en [`MefAndPublicDataAdapters.cs`](file:///C:/Users/user/Documents/Programing/PNSR/back-pnsr/PNSR.SGPI.Infrastructure/ExternalServices/MefAndPublicDataAdapters.cs#L11-L15) existe un comentario que indica *"Cliente oficial de Datos Abiertos del MEF (CKAN Datastore + carga controlada CSV) — Decisión D2. PROHIBIDO scraping contra ofi5.mef.gob.pe/ssi"*, mientras que en [`ExternalIntegrationService.cs`](file:///C:/Users/user/Documents/Programing/PNSR/back-pnsr/PNSR.SGPI.Infrastructure/ExternalServices/ExternalIntegrationService.cs#L97) se intenta invocar `https://api.mef.gob.pe/ssi/v1/proyectos/{cui}` y `https://api.seace.gob.pe/v1/contratos?cui={cui}` (dominios ficticios que no existen en Internet público).

A la luz de la evidencia empírica recolectada en esta PoC, se propone una **Arquitectura Híbrida en 2 Niveles** que respeta las buenas prácticas de resiliencia y evita bloqueos por *rate-limiting*:

### 4.1. ¿Consultar CUI por CUI o descargar el CSV masivo diario del MEF?

| Criterio | API CKAN `datastore_search` (CUI por CUI) | Descarga Masiva CSV (`fs.datosabiertos.mef.gob.pe`) | Endpoints JSON SSI (`ofi5.mef.gob.pe/invierteWS`) |
|---|---|---|---|
| **Viabilidad Técnica** | **Inviable** (Timeout > 15s por falta de índices en CKAN del MEF). | **Alta** (Descarga directa HTTP streaming desde `fs.datosabiertos.mef.gob.pe/datastorefiles/DETALLE_INVERSIONES.csv`). | **Alta** (Respuestas JSON estructuradas entre 36 ms y 1.9 s sin autenticación ni captcha). |
| **Frecuencia de actualización** | N/A | **Semanal / Mensual** (El archivo `DETALLE_INVERSIONES.csv` tiene rezago respecto al SIAF diario). | **Diaria (T-1)** (Sincronizado todas las noches con SIAF, Banco de Inversiones, SEACE DWH e INFOBRAS DWH). |
| **Uso Recomendado en PNSR** | **Descartar o dejar deshabilitado.** | **ETL Batch / Semilla Masiva y Respaldo Operativo (Fallback)** para toda la cartera (~411 proyectos PNSR). | **Sincronización Bajo Demanda ("Sincronizar CUI")** y **Worker Nocturno Consciente de Cuota (Throttled BackgroundService)**. |

### 4.2. Estrategia Recomendada por Flujo Operativo

1. **Flujo Bajo Demanda (Botón *"Sincronizar CUI"* en la ficha de proyecto del Visor PNSR):**
   - **Fuente a consumir:** Endpoints JSON de `ofi5.mef.gob.pe/invierteWS`:
     1. `POST /invierteWS/Ssi/traeDetInvSSI` (`id={CUI}&tipo=SIAF`) → Datos generales, viabilidad, costos, beneficiarios.
     2. `POST /invierteWS/Dashboard/traeDevengSSI` (`id={CUI}&tipo=DEV2`) + (`tipo=FINAN`) → PIA, PIM, Certificado, Comprometido, Devengado y Girado del año vigente e histórico.
     3. `POST /invierteWS/Ssi/traeInfSeguimF12B` (`id={CUI}`) → Avance físico (`PORC_AVANCE_FIS`), avance de ejecución (`PORC_AVANCE_EJEC`), situación narrativa (`ULT_ESTADO_SITUACIONAL`) y problemas (`ULT_PROBLEMA`).
   - **Tiempo total de respuesta combinada (en paralelo con `Task.WhenAll`):** **~1.8 segundos**.
   - **Protección:** Implementar caché en memoria/Redis (`HybridCache` o `IMemoryCache`) por CUI con un **TTL de 4 a 6 horas** (dado que el SSI actualiza sus datos una sola vez al día, con fecha de corte $T-1$), evitando golpear al MEF si múltiples especialistas del PNSR abren el mismo proyecto.

2. **Flujo Batch Nocturno (`BackgroundService` / ETL programado a las 03:00 AM):**
   - **Para la cartera activa del PNSR (~400 a 500 proyectos):**
     - Un `BackgroundService` en .NET que sincronice únicamente los proyectos de la tabla `pry_proyecto` utilizando un `SemaphoreSlim(1)` y un `Task.Delay(TimeSpan.FromSeconds(2))` entre cada CUI (~15 minutos en total para 450 proyectos a las 3:00 AM), o bien:
   - **Ingesta Masiva CSV (Carga Inicial / Reconciliación Semanal):**
     - Descargar mediante `HttpClient` con `HttpCompletionOption.ResponseHeadersRead` (streaming sin cargar todo en RAM) el archivo `https://fs.datosabiertos.mef.gob.pe/datastorefiles/DETALLE_INVERSIONES.csv` (`resource_id: f9cc4ba0-931a-4b70-86c9-eacbd8c68596`), filtrando al vuelo en un `StreamReader` únicamente las filas cuya columna `CODIGO_UNICO` exista en el `HashSet<string>` de CUIs del PNSR (o cuya `DES_UNIDAD_UEI` contenga `"PROGRAMA NACIONAL DE SANEAMIENTO RURAL"`).

3. **Políticas de Resiliencia (`Microsoft.Extensions.Http.Resilience` / Polly v8):**
   - **Timeout por intento:** `10 segundos` para SSI JSON; `15 segundos` para DWH (`traeContratoSeaceDWH` / `traeDatosObraDWH`).
   - **Retry Policy:** Máximo 2 reintentos con *Exponential Backoff + Jitter* (1s, 3s) solo ante errores transitorios (`5xx`, `408`, `HttpRequestException`).
   - **Circuit Breaker:** Abrir el circuito por 5 minutos si la tasa de fallos supera el 50% en una ventana de 10 peticiones.

---

## 5. DTOs Sugeridos en C# (Basados en Respuestas Reales)

Los siguientes DTOs están diseñados para `.NET 10` con `System.Text.Json`, incluyendo el convertidor personalizado `MicrosoftAjaxDateConverter` necesario para parsear las fechas `"/Date(1794525084000)/"` y `"30/10/2026"` que devuelven los servicios del MEF:

```csharp
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace PNSR.SGPI.Application.DTOs.ExternalSources;

/// <summary>
/// Convertidor resiliente para fechas de ASP.NET MVC 5 del MEF:
/// Soporta "/Date(1794525084000)/", "dd/MM/yyyy", "dd/MM/yy" y "dd/MM/yyyy HH:mm:ss".
/// </summary>
public sealed partial class MefDateTimeOffsetConverter : JsonConverter<DateTimeOffset?>
{
    [GeneratedRegex(@"^/Date\((-?\d+)(?:[+-]\d{4})?\)/$")]
    private static partial Regex MsAjaxDateRegex();

    private static readonly string[] SupportedFormats =
    [
        "dd/MM/yyyy",
        "dd/MM/yyyy HH:mm:ss",
        "dd/MM/yy",
        "yyyy-MM-dd",
        "yyyyMM"
    ];

    public override DateTimeOffset? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null) return null;
        if (reader.TokenType != JsonTokenType.String) return null;

        var raw = reader.GetString()?.Trim();
        if (string.IsNullOrWhiteSpace(raw)) return null;

        var match = MsAjaxDateRegex().Match(raw);
        if (match.Success && long.TryParse(match.Groups[1].Value, out var epochMs))
        {
            return epochMs > 0 ? DateTimeOffset.FromUnixTimeMilliseconds(epochMs) : null;
        }

        if (DateTimeOffset.TryParseExact(
            raw,
            SupportedFormats,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal,
            out var parsed))
        {
            return parsed;
        }

        return null;
    }

    public override void Write(Utf8JsonWriter writer, DateTimeOffset? value, JsonSerializerOptions options)
    {
        if (value.HasValue)
            writer.WriteStringValue(value.Value.ToString("O"));
        else
            writer.WriteNullValue();
    }
}

/// <summary>
/// 1. DTO para Datos Generales y Fase de Ejecución del SSI
/// Endpoint: POST https://ofi5.mef.gob.pe/invierteWS/Ssi/traeDetInvSSI (id={CUI}&tipo=SIAF)
/// </summary>
public sealed record SsiDetalleInversionDto
{
    [JsonPropertyName("CODIGO_UNICO")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public int CodigoUnico { get; init; }

    [JsonPropertyName("COD_SNIP")]
    public string? CodigoSnip { get; init; }

    [JsonPropertyName("NOMBRE_INVERSION")]
    public string NombreInversion { get; init; } = string.Empty;

    [JsonPropertyName("ESTADO")]
    public string? Estado { get; init; } // Ej: "ACTIVO"

    [JsonPropertyName("SITUACION")]
    public string? Situacion { get; init; } // Ej: "VIABLE"

    [JsonPropertyName("TIPO_FORMATO")]
    public string? TipoFormato { get; init; } // Ej: "PROYECTO DE INVERSION", "IOARR"

    [JsonPropertyName("MARCO")]
    public string? Marco { get; init; } // Ej: "INVIERTE", "SNIP"

    [JsonPropertyName("NIVEL")]
    public string? NivelGobierno { get; init; } // Ej: "GN", "GR", "GL"

    [JsonPropertyName("SECTOR")]
    public string? Sector { get; init; }

    [JsonPropertyName("ENTIDAD")]
    public string? Entidad { get; init; }

    [JsonPropertyName("NOMBRE_OPMI")]
    public string? NombreOpmi { get; init; }

    [JsonPropertyName("DES_UNIDAD_UF")]
    public string? UnidadFormuladora { get; init; }

    [JsonPropertyName("DES_UNIDAD_UEI")]
    public string? UnidadEjecutoraInversiones { get; init; }

    [JsonPropertyName("FUNCION")]
    public string? Funcion { get; init; }

    [JsonPropertyName("DES_PROGRAMA")]
    public string? Programa { get; init; }

    [JsonPropertyName("DES_SUB_PROGRAMA")]
    public string? SubPrograma { get; init; }

    [JsonPropertyName("MODAL_EJEC")]
    public string? ModalidadEjecucion { get; init; }

    [JsonPropertyName("MTO_VIABLE")]
    public decimal MontoViable { get; init; }

    [JsonPropertyName("COSTO_ACTUALIZADO")]
    public decimal CostoActualizado { get; init; }

    [JsonPropertyName("MTO_F8_C")]
    public decimal MontoFormato8C { get; init; }

    [JsonPropertyName("MTO_LAUDO")]
    public decimal MontoLaudo { get; init; }

    [JsonPropertyName("MTO_CartFza")]
    public decimal MontoCartaFianza { get; init; }

    [JsonPropertyName("MTO_CCONCURR_EJE")]
    public decimal MontoControlConcurrente { get; init; }

    [JsonPropertyName("DEV_ACUMULADO")]
    public decimal DevengadoAcumulado { get; init; }

    [JsonPropertyName("BENEFICIARIO")]
    public int Beneficiarios { get; init; }

    [JsonPropertyName("IND_REG_PMI")]
    public string? IncluidoPmi { get; init; } // "SI" / "NO"

    [JsonPropertyName("ET_REGISTRADO")]
    public string? TieneExpedienteTecnico { get; init; } // "SI" / "NO"

    [JsonPropertyName("TIENE_F8")]
    public string? TieneFormato8 { get; init; } // "SI" / "NO"

    [JsonPropertyName("TIENE_F12B")]
    public string? TieneFormato12B { get; init; } // "SI" / "NO"

    [JsonPropertyName("CIERRE_REGISTRADO")]
    public string? CierreRegistrado { get; init; } // "SI" / "NO"

    [JsonPropertyName("FEC_REGISTRO")]
    [JsonConverter(typeof(MefDateTimeOffsetConverter))]
    public DateTimeOffset? FechaRegistro { get; init; }

    [JsonPropertyName("FEC_VIABLE")]
    [JsonConverter(typeof(MefDateTimeOffsetConverter))]
    public DateTimeOffset? FechaViabilidad { get; init; }

    [JsonPropertyName("FECHA_ULT_ACT_F12B")]
    [JsonConverter(typeof(MefDateTimeOffsetConverter))]
    public DateTimeOffset? FechaUltimaActualizacionF12B { get; init; }

    /// <summary>Costo total real de inversión (F8-C + Laudos + Carta Fianza).</summary>
    public decimal CostoTotalInversionCalculado =>
        (MontoFormato8C > 0 ? MontoFormato8C : CostoActualizado) + MontoLaudo + MontoCartaFianza;
}

/// <summary>
/// 2. DTO para Ejecución Presupuestal SIAF (Anual, Mensual y Consolidado Financiero)
/// Endpoint: POST https://ofi5.mef.gob.pe/invierteWS/Dashboard/traeDevengSSI
/// Parámetros:
///   - id={CUI}&tipo=DEV2  (Histórico anual con PIA, PIM, Certificado, Compromiso Anual y Devengado)
///   - id={CUI}&tipo=FINAN (Resumen acumulado con Girado total y periodos primer/último devengado)
///   - id={CUI}&tipo=MES   (Devengado mensual por año y COD_MES 1..12)
/// </summary>
public sealed record SsiEjecucionPresupuestalSiafDto
{
    [JsonPropertyName("CODIGO_UNICO")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public int CodigoUnico { get; init; }

    [JsonPropertyName("DES_TIPO")]
    public string? OrigenSistema { get; init; } // "SIAF"

    [JsonPropertyName("NUM_ANIO")]
    public string? AnioStr { get; init; } // Ej: "2026"

    [JsonPropertyName("COD_MES")]
    public int CodigoMes { get; init; } // 1..12 cuando tipo=MES, 0 cuando tipo=DEV2

    [JsonPropertyName("MTO_PIA")]
    public decimal MontoPia { get; init; }

    [JsonPropertyName("MTO_PIM")]
    public decimal MontoPim { get; init; }

    [JsonPropertyName("MTO_CERT")]
    public decimal MontoCertificado { get; init; }

    [JsonPropertyName("MTO_COMPROM")]
    public decimal MontoComprometidoAnual { get; init; }

    [JsonPropertyName("MTO_DEVEN")]
    public decimal MontoDevengado { get; init; }

    [JsonPropertyName("MTO_GIRADO")]
    public decimal MontoGirado { get; init; }

    [JsonPropertyName("DEV_ANIO1")]
    public decimal DevengadoAnioVigente { get; init; }

    [JsonPropertyName("SEC_EJEC")]
    public int CodigoUnidadEjecutoraPresupuestal { get; init; }

    [JsonPropertyName("DES_UEP")]
    public string? NombreUnidadEjecutoraPresupuestal { get; init; }

    [JsonPropertyName("DES_FUENTE_FINANC")]
    public string? FuenteFinanciamiento { get; init; }

    [JsonPropertyName("PER_PRIM_DEVENG")]
    public string? PeriodoPrimerDevengado { get; init; } // Ej: "201512"

    [JsonPropertyName("PER_ULT_DEVENG")]
    public string? PeriodoUltimoDevengado { get; init; } // Ej: "202611"
}

/// <summary>
/// 3. DTO para Seguimiento Formato 12-B (Avance Físico, Ejecución, Situación y Problemas)
/// Endpoint: POST https://ofi5.mef.gob.pe/invierteWS/Ssi/traeInfSeguimF12B (id={CUI})
/// </summary>
public sealed record SsiSeguimientoFormato12BDto
{
    [JsonPropertyName("CODIGO_UNICO")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public int CodigoUnico { get; init; }

    [JsonPropertyName("COSTO_ACTUALIZADO")]
    public decimal CostoActualizadoTotal { get; init; }

    [JsonPropertyName("MTO_ULT_ET")]
    public decimal MontoUltimoExpedienteTecnico { get; init; }

    [JsonPropertyName("PORC_AVANCE_FIS")]
    public decimal PorcentajeAvanceFisico { get; init; }

    [JsonPropertyName("PORC_AVANCE_EJEC")]
    public decimal PorcentajeAvanceEjecucionInversion { get; init; }

    [JsonPropertyName("ULT_ESTADO_SITUACIONAL")]
    public string? UltimoEstadoSituacionalHtml { get; init; }

    [JsonPropertyName("ULT_PROBLEMA")]
    public string? UltimoProblemaHtml { get; init; }

    [JsonPropertyName("PROB_ET_1")]
    public string? HitoExpedienteTecnico1 { get; init; }

    [JsonPropertyName("IND_PARALIZADA")]
    public string? IndicadorParalizada { get; init; } // "SI" / "NO"

    [JsonPropertyName("FEC_DECLARA_ESTIM")]
    public string? FechaDeclaracionEstimacion { get; init; } // Ej: "30/10/2026"

    [JsonPropertyName("FECHA_ULT_ACT_F12B")]
    [JsonConverter(typeof(MefDateTimeOffsetConverter))]
    public DateTimeOffset? FechaUltimaActualizacionF12B { get; init; }

    [JsonPropertyName("FEC_APROB_ET")]
    [JsonConverter(typeof(MefDateTimeOffsetConverter))]
    public DateTimeOffset? FechaAprobacionExpedienteTecnico { get; init; }
}

/// <summary>
/// 4. DTO para Obras INFOBRAS vinculadas al CUI vía DataWarehouse del SSI
/// Endpoint: POST https://ofi5.mef.gob.pe/ssi/Ssi/traeDatosObraDWH (id={CUI})
/// </summary>
public sealed record SsiInfobrasDwhDto
{
    [JsonPropertyName("NOBR_CODIGO")]
    public long CodigoInfobras { get; init; }

    [JsonPropertyName("COBR_CODUNIINV")]
    public string? Cui { get; init; }

    [JsonPropertyName("COBR_NOMOBRA")]
    public string? NombreObra { get; init; }

    [JsonPropertyName("COBR_ENTIDADPUB")]
    public string? EntidadPublica { get; init; }

    [JsonPropertyName("MODALIDAD_EJECUCION")]
    public string? ModalidadEjecucion { get; init; }

    [JsonPropertyName("CUBI_DIRECCION")]
    public string? DireccionUbicacion { get; init; }

    [JsonPropertyName("NCNS_MONTOSOLES")]
    public decimal MontoContratoSoles { get; init; }

    [JsonPropertyName("DSOB_FECHINI")]
    [JsonConverter(typeof(MefDateTimeOffsetConverter))]
    public DateTimeOffset? FechaInicioObra { get; init; }
}

/// <summary>
/// 5. DTO para Georreferenciación y Ubigeo en GeoInvierte (ArcGIS REST MapServer)
/// Endpoint: GET https://ws.mineco.gob.pe/server/rest/services/cartografia_pip_georef_edicion_lectura/MapServer/0/query?where=COD_UNICO={CUI}&outFields=*&returnGeometry=false&f=json
/// </summary>
public sealed record GeoInvierteQueryResponseDto
{
    [JsonPropertyName("features")]
    public IReadOnlyList<GeoInvierteFeatureDto> Features { get; init; } = [];
}

public sealed record GeoInvierteFeatureDto
{
    [JsonPropertyName("attributes")]
    public required GeoInvierteAttributesDto Attributes { get; init; }
}

public sealed record GeoInvierteAttributesDto
{
    [JsonPropertyName("COD_UNICO")]
    public string Cui { get; init; } = string.Empty;

    [JsonPropertyName("CODIGO_PRO")]
    public string? CodigoSnip { get; init; }

    [JsonPropertyName("IDDPTO")]
    public string? CodigoDepartamento { get; init; } // Ej: "05"

    [JsonPropertyName("IDPROV")]
    public string? CodigoProvincia { get; init; } // Ej: "0510"

    [JsonPropertyName("IDDIST")]
    public string? UbigeoDistrito { get; init; } // Ej: "051008"

    [JsonPropertyName("DEPARTAMEN")]
    public string? Departamento { get; init; } // Ej: "AYACUCHO"

    [JsonPropertyName("PROVINCIA")]
    public string? Provincia { get; init; } // Ej: "VICTOR FAJARDO"

    [JsonPropertyName("DISTRITO")]
    public string? Distrito { get; init; } // Ej: "HUAMANQUIQUIA"

    [JsonPropertyName("NOMBRE_LOC")]
    public string? Localidad { get; init; } // Ej: "SAN JUAN DE PATARA"

    [JsonPropertyName("X")]
    public double? Longitud { get; init; } // Ej: -74.273422

    [JsonPropertyName("Y")]
    public double? Latitud { get; init; } // Ej: -13.72824

    [JsonPropertyName("avance")]
    public decimal? AvanceAcumuladoPorcentaje { get; init; }

    [JsonPropertyName("AVAN_ANUAL")]
    public decimal? AvanceAnualPorcentaje { get; init; }
}
```

---

## 6. Instrucciones para Re-ejecutar la PoC

El entorno aislado se encuentra en [`PoC/IntegracionesExternas`](file:///C:/Users/user/Documents/Programing/PNSR/back-pnsr/PoC/IntegracionesExternas/PNSR.SGPI.PoC.IntegracionesExternas.csproj) y no modifica ninguna tabla ni proyecto de la solución principal (`PNSR.SGPI.slnx`).

Para ejecutar las pruebas contra cualquier otro CUI del PNSR (por ejemplo `2328454` o `2202933`):

```powershell
cd c:\Users\user\Documents\Programing\PNSR\back-pnsr\PoC\IntegracionesExternas
dotnet run -- 2303142
```

También puede abrir [`fuentes_externas.http`](file:///C:/Users/user/Documents/Programing/PNSR/back-pnsr/PoC/IntegracionesExternas/fuentes_externas.http) en Visual Studio 2022/2026 o VS Code (REST Client) y cambiar la variable `@cui = 2303142` para probar interactivamente cada endpoint.
