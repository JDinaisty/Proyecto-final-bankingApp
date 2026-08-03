# Artemis Banking Pro (ABP)

Artemis Banking Pro es una plataforma de banca digital integral a nivel empresarial diseñada para
gestionar operaciones financieras, administración de clientes, préstamos, tarjetas de crédito y una
pasarela de pagos B2B integrada (Hermes Pay).

##  1. Visión General

El sistema está dividido en dos frentes principales que operan sobre la misma lógica de negocio y
base de datos:
1. WebApp (ASP.NET Core MVC): Portal bancario para Administradores (gestión de la entidad),
Cajeros (operaciones en sucursal) y Clientes (banca en línea).
2. Web API (RESTful): Interfaz para la gestión remota administrativa y el ecosistema de
procesamiento de pagos Hermes Pay para usuarios de tipo Comercio.

##  2. Arquitectura del Sistema

El proyecto implementa estrictamente Onion Architecture (Arquitectura Cebolla) para garantizar
un alto desacoplamiento, mantenibilidad y facilidad de prueba.

## Capas del Proyecto

```
Core.Domain: Contiene las entidades base (SavingsAccount, Loan, CreditCard,
Commerce, etc.), enums y excepciones de dominio. No tiene dependencias externas.
Core.Application: Contiene las interfaces (Contratos), DTOs, ViewModels, perfiles de
AutoMapper, y los casos de uso.
WebApp: Utiliza Servicios Genéricos inyectados.
WebAPI: Implementa los patrones CQRS (Command Query Responsibility Segregation) y
Mediator (vía MediatR) junto con Behaviors de validación (FluentValidation).
Infrastructure.Persistence: Implementación de acceso a datos utilizando Entity Framework
Core (Code First). Contiene el ApplicationDbContext, configuraciones Fluent API y los
Repositorios Genéricos.
Infrastructure.Identity: Contexto aislado (IdentityContext) para ASP.NET Identity.
Maneja usuarios, roles, JWT y el seeding inicial.
Infrastructure.Shared: Servicios transversales (ej. envío de correos electrónicos vía
SMTP/SendGrid).
Presentation.WebApp: Controladores MVC, Vistas (Razor + Bootstrap) y manejo de sesiones
mediante Cookies.
Presentation.WebAPI: Endpoints RESTful, configuración de Swagger y autenticación
mediante JWT Bearer.
```
## 3. Tecnologías y Herramientas

## Backend: C# 13, .NET 9.0 expand


```
Persistencia: SQL Server, Entity Framework Core 9.
Seguridad: ASP.NET Core Identity, JWT (JSON Web Tokens), Hash SHA-256 (para CVC de
tarjetas).
Mapeo y Validación: AutoMapper, FluentValidation, DataAnnotations.
Patrones: CQRS, Mediator, Generic Repository, Dependency Injection.
Auditoría y Logs: Serilog (Logging estructurado) y Global Exception Handler (basado en RFC
7807 Problem Details).
Testing: xUnit, Moq/NSubstitute (Pruebas unitarias y de integración).
Frontend: Razor Pages, Bootstrap 5.
```
## 4. Módulos y Roles

El sistema utiliza Autorización Basada en Roles con estricta segregación de plataformas.

### 1. Administrador (Acceso a WebApp y Web API)

```
Dashboard: KPIs del banco (transacciones, deuda promedio, clientes activos).
Gestión de Usuarios: CRUD de usuarios (asignación automática de cuentas de ahorro
principales).
Préstamos: Aprobación de préstamos, cálculo de amortización y análisis de riesgo en tiempo
real.
Tarjetas y Cuentas: Emisión de plásticos, ajuste de límites y cancelación de productos.
```
### 2. Cajero (Solo WebApp)

```
Operaciones de Sucursal: Depósitos, Retiros, Transacciones a Terceros.
Gestión de Deuda: Pago a Tarjetas de Crédito y Préstamos (implementa validaciones
estrictas para evitar sobrepagos).
Auditoría: Todas sus operaciones quedan registradas bajo su CashierId.
```
### 3. Cliente (Solo WebApp)

```
Banca Móvil: Visualización de sus productos financieros activos.
Transacciones: Pagos propios, transferencias express, registro de beneficiarios.
Avance de Efectivo: Retiro de fondos desde Tarjeta de Crédito hacia Cuenta de Ahorro
(aplica 6.25% de interés automático a la deuda).
```
### 4. Comercio (Solo Web API - Hermes Pay)

```
Procesamiento: No tiene acceso al entorno web. Autentica vía JWT para consumir el
endpoint de Hermes Pay.
Hermes Pay: Evalúa una tarjeta (16 dígitos, expiración, hash CVC), verifica límite y fondos,
debita de la tarjeta del cliente y acredita fondos en la cuenta del comercio de forma
transaccional.
```
### tune

### chat_spark


## ⚙ 5. Flujos Financieros y Lógica de Negocio Crítica

### A. Sistema de Amortización (Préstamos)

La plataforma utiliza el Sistema Francés para calcular las tablas de amortización en el momento de
la asignación. Genera una cuota fija mensual, balanceando intereses y abonos a capital.
_Recálculo Dinámico:_ Al alterar la tasa de interés anual de un préstamo, el sistema recalcula
únicamente las cuotas futuras pendientes, manteniendo intacto el historial de pagos.

### B. Evaluador de Riesgo de Crédito

Antes de emitir un préstamo, el sistema evalúa la "Deuda Promedio" de los clientes del banco. Si la
_deuda actual + deuda proyectada_ del cliente supera el promedio general, el sistema emite una
advertencia de Alto Riesgo, requiriendo confirmación manual del Administrador (vía bandera
confirmHighRisk en la API).

### C. Procesos en Segundo Plano (Background Services)

Un HostedService (o Azure Function simulada) se ejecuta de forma diaria a medianoche. Revisa
la tabla AmortizationQuotas y marca el flag IsLate = true en aquellas cuotas cuya fecha de
vencimiento haya expirado y no estén saldadas, pasando automáticamente el préstamo a estado
de Mora.

### D. Seguridad de Tarjetas de Crédito

Las tarjetas generan automáticamente un CVC de 3 dígitos. Por seguridad PCI-DSS simplificada,
el CVC nunca se guarda en texto plano. Se procesa un hash SHA-256 (columna CVCHash). Durante
un pago en Hermes Pay, el CVC entrante se somete a hash y se compara con la base de datos. Los
endpoints y vistas solo retornan los _últimos 4 dígitos_ (MaskedCardNumber).

## 6. Seguridad, Logging y Manejo de Errores

```
Doble Contexto EF Core: ApplicationDbContext (Dominio) e IdentityContext
(Usuarios/Roles) están separados. Las relaciones se manejan mediante strings o Guids
(ej. ClientId) de forma lógica, sin llaves foráneas estrictas de navegación entre contextos,
preservando la escalabilidad de microservicios.
Serilog: Toda transacción, avance de efectivo, pago o creación de producto se registra en
archivos de texto/consola. Jamás se loguean contraseñas o tarjetas completas.
Global Exception Handling: Los errores no controlados se interceptan en un middleware y
retornan estructuras estandarizadas ProblemDetails, evitando exponer el Stack Trace al
frontend o consumidor de la API.
```
## 7. Instalación y Despliegue

### Requisitos Previos

#### .NET 9.0 SDK

```
SQL Server (LocalDB o instancia de servidor)
```

```
IDE (Visual Studio 2022 / Rider / VS Code)
```
### Pasos de Configuración

```
1. Clonar el Repositorio:
```
```
git clone https://github.com/tu-usuario/ArtemisBankingPro.git
cd ArtemisBankingPro
```
```
2. Configurar Cadenas de Conexión: Abre appsettings.json en los proyectos
Presentation.WebApp y Presentation.WebAPI y configura tus strings de conexión:
```
```
"ConnectionStrings": {
"DefaultConnection": "Server=.;Database=ArtemisBanking_Domain;Trusted_Conn
"IdentityConnection": "Server=.;Database=ArtemisBanking_Identity;Trusted_C
}
```
```
3. Aplicar Migraciones (Package Manager Console):
```
```
# Proyecto Infrastructure.Persistence
Update-Database -Context ApplicationDbContext -Project Infrastructure.Persis
# Proyecto Infrastructure.Identity
Update-Database -Context IdentityContext -Project Infrastructure.Identity -S
```
```
4. Seeding de Datos Inicial: Al iniciar la aplicación por primera vez, el sistema creará
automáticamente los roles e insertará 4 usuarios activos (Admin, Cajero, Cliente y Comercio).
Contraseña por defecto: 123{Rol}# (Ej. 123Admin#).
5. Ejecutar:
Establecer múltiples proyectos de inicio si se desea probar todo: Presentation.WebApp
(Puerto: 5000) y Presentation.WebAPI (Puerto: 5001).
```
## 8. Testing

El proyecto incluye una suite completa de pruebas:
Unit Tests (xUnit & Moq): Validación del cálculo del sistema francés, reglas de negocio de
Hermes Pay (fondos insuficientes, CVC incorrecto), y validación de FluentValidation para
CQRS.
Integration Tests: Utilizando InMemoryDatabase o TestContainers para asegurar que los
Repositorios interactúan correctamente con Entity Framework.
Para ejecutar las pruebas:


```
dotnet test
```
_Desarrollado según las especificaciones del documento funcional ABP 2026._


