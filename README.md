# CitasApp

Aplicación web multiplataforma para gestionar citas desde un navegador.

## Ejecutar

Requiere el SDK de .NET 8. Desde la raíz del repositorio:

```powershell
dotnet run --project Citaspp.Web\Citaspp.Web\Citaspp.Web.csproj --launch-profile http
```

Abre `http://localhost:5020`. La API y su documentación OpenAPI están disponibles en `/swagger`.

## Almacenamiento y despliegue

La agenda permite navegar por semanas y meses, y crear, editar o eliminar citas. Firebase es obligatorio para acceder a las citas: las lecturas se solicitan directamente a Firestore, y cada modificación espera confirmación y lectura de vuelta desde el servidor. Si no hay conexión, la aplicación avisa y oculta los datos que ya no puede confirmar; no presenta la caché como agenda actual.

El servidor ASP.NET Core también expone una API de pruebas con una base SQLite en `%LOCALAPPDATA%\Citaspp\citas.db`; se puede cambiar su ruta con `CITASPP_DATABASE_PATH`.

## Prueba pública en GitHub Pages

El flujo de GitHub Actions publica automáticamente la versión WebAssembly estática al subir cambios a `main`. La aplicación y el código serán públicos. Las citas se guardan en Firebase y no se envían a GitHub.

Antes del primer despliegue, en el repositorio abre **Settings > Pages** y elige **GitHub Actions** como origen de publicación. La página estará en `https://<usuario>.github.io/<repositorio>/`.

Las citas y la configuración compartida (horario, trabajadores, servicios y festivos) se guardan en Cloud Firestore y se actualizan entre dispositivos. El service worker solicita los archivos actuales de la web cuando hay conexión; conserva la caché solo como recurso técnico para poder abrir la aplicación sin red, nunca como fuente de citas.

### Activar Firebase Firestore

1. Crea un proyecto Firebase, registra una aplicación web y activa **Cloud Firestore**.
2. En **Authentication > Sign-in method**, activa **Correo electrónico/contraseña**. Crea manualmente la cuenta inicial de administración; la aplicación no ofrece registro público.
3. En **Configuración del proyecto > Tus aplicaciones**, copia la configuración web en `Citaspp.Web\Citaspp.Web.Client\wwwroot\firebase-config.js`, sustituyendo los campos `PEGA_AQUI_...`.
4. Comprueba que el UID inicial esté en `firebaseAdminUids` dentro de `firebase-config.js` y como administrador en `Citaspp.Web\firestore.rules`.
5. Publica las reglas desde la carpeta `Citaspp.Web`:

   ```powershell
   firebase deploy --only firestore:rules --project <project-id>
   ```

6. En Firebase Authentication, añade `lacastellanosf-ship-it.github.io` a los dominios autorizados.
7. Publica los cambios de la aplicación en GitHub Pages e inicia sesión con la cuenta de administración.

Desde **Configuración > Accesos**, la cuenta de administración puede añadir UID de usuarios ya creados en **Authentication > Users**. Solo esa cuenta puede conceder acceso; los demás usuarios autorizados pueden editar la configuración compartida.

La primera vez que se abra la agenda en Firebase, la configuración local del dispositivo administrador se copia a `configuracion/agenda`. Inicia sesión primero desde el dispositivo cuya configuración quieras conservar. Las citas de IndexedDB también se importan una sola vez si `eventos` está vacío. Los datos locales de otros dispositivos no se importan una vez creados esos datos en Firestore.

La configuración web de Firebase no es una contraseña; el control de acceso lo aplican las reglas de Firestore. No pongas contraseñas ni claves privadas de cuentas de servicio en `firebase-config.js`, y no cambies las reglas para permitir acceso público.

## Funciones

- Agenda en franjas de 15 minutos, inicialmente para dos trabajadores.
- Agenda semanal navegable y calendario para elegir la fecha.
- Alta, edición y eliminación de citas con cliente, teléfono, trabajador, servicio, fecha y hora.
- Nombres y colores de agenda personalizables para cada trabajador.
- Validación del teléfono: 9 dígitos nacionales o 12 dígitos con prefijo internacional.
- Duración de cada cita según el servicio y validación de solapes y horario.
- Configuración de días y horas laborables, número de trabajadores y servicios.
- Festivos locales guardados en la base de datos y editables desde Configuración.
- Importación de festivos desde CSV UTF-8. Columnas `fecha,nombre`; fechas `AAAA-MM-DD` o `DD/MM/AAAA`, con coma o punto y coma. Puede incluir cabecera:

```csv
fecha,nombre
2026-01-01,Año Nuevo
2026-01-06,Epifanía del Señor
```

La primera ejecución precarga los festivos de León para 2026. Los calendarios de años posteriores deben añadirse en Configuración; la descarga y actualización automática desde una fuente oficial queda pendiente.
