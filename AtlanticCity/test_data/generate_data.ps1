$filePath = "c:\Users\raulp\OneDrive\Documents\Proyectos\DBS\AtlanticCity\test_data\carga_masiva_500.csv"
$data = New-Object System.Collections.Generic.List[string]
$data.Add("Id,Nombre,Correo,Monto,Fecha,Referencia")

for ($i = 1; $i -le 500; $i++) {
    $id = $i
    $nombre = "Usuario $i"
    $correo = "usuario$i@example.com"
    $monto = $i * 10.5
    $fecha = (Get-Date).ToString("yyyy-MM-dd")
    $referencia = "REF-AC-$( $i.ToString('000') )"
    
    $data.Add("$id,$nombre,$correo,$monto,$fecha,$referencia")
}

$data | Out-File -FilePath $filePath -Encoding utf8
Write-Host "Archivo generado en $filePath"
