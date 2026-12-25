# GALIA para Windows

[Descargar el último instalador](https://github.com/informaticaclase039-source/sistema-contable/releases/latest/download/Instalar-GALIA.exe)

Cierre GALIA y ejecute el instalador una vez para activar las actualizaciones por internet. Use el acceso directo GALIA Contabilidad. La primera versión compatible es 0.2.4. Los archivos sueltos del repositorio son históricos. Use siempre el instalador de Releases.

Al abrir, Inicio.exe consulta la última publicación, verifica la firma RSA y el SHA-256, comprueba que la versión sea superior y ejecuta las pruebas antes del reemplazo. Si el servidor no responde, continúa con la versión instalada. Los datos de cada empresa permanecen en su carpeta local. El actualizador y la guía requieren instalar el paquete completo si cambian. La firma del manifiesto no es una firma Authenticode del instalador.

## Publicar

Los cambios al programa enviados a main activan Publicar GALIA. El flujo compila con .NET Framework y NSIS en Windows, prueba con libros temporales, firma con el secreto GALIA_RELEASE_KEY y publica en Releases. El número de versión se deriva del número de ejecución del flujo. Mantenga restringido el acceso de escritura. No publique claves privadas ni datos de clientes. Para compilar localmente ejecute construir.ps1 con Windows PowerShell. Los resultados quedan en salida.

Piloto de uso interno, sin emisión fiscal.
