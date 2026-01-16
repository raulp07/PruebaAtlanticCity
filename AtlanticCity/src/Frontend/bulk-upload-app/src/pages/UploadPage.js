import React, { useState, useCallback } from 'react';
import { useNavigate } from 'react-router-dom';
import { useDropzone } from 'react-dropzone';
import api from '../services/api';
import toast from 'react-hot-toast';

/**
 * Página para subir nuevos archivos (Excel/CSV) al sistema.
 */
const UploadPage = () => {
    // ESTADOS
    const [file, setFile] = useState(null);               // Archivo seleccionado
    const [uploading, setUploading] = useState(false);    // Estado de la petición HTTP
    const [uploadProgress, setUploadProgress] = useState(0); // % de subida del archivo
    const navigate = useNavigate();

    /**
     * Callback cuando se suelta o selecciona un archivo
     */
    const onDrop = useCallback((acceptedFiles) => {
        if (acceptedFiles.length > 0) {
            const selectedFile = acceptedFiles[0];

            // VALIDACIONES DE CLIENTE
            const validExtensions = ['.xlsx', '.xls', '.csv'];
            const ext = selectedFile.name.substring(selectedFile.name.lastIndexOf('.')).toLowerCase();

            if (!validExtensions.includes(ext)) {
                toast.error('Formato no válido. Use Excel (.xlsx, .xls) o CSV');
                return;
            }

            // Validar tamaño máximo (50MB) para evitar saturar el servidor
            if (selectedFile.size > 50 * 1024 * 1024) {
                toast.error('El archivo es muy grande. Máximo 50MB');
                return;
            }

            setFile(selectedFile);
        }
    }, []);

    // Configuración de react-dropzone
    const { getRootProps, getInputProps, isDragActive } = useDropzone({
        onDrop,
        accept: {
            'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet': ['.xlsx'],
            'application/vnd.ms-excel': ['.xls'],
            'text/csv': ['.csv']
        },
        maxFiles: 1
    });

    /**
     * Envía el archivo al API Gateway
     */
    const handleUpload = async () => {
        if (!file) {
            toast.error('Selecciona un archivo primero');
            return;
        }

        setUploading(true);
        setUploadProgress(0);

        // Preparar datos en formato Multipart (requerido para archivos)
        const formData = new FormData();
        formData.append('file', file);

        try {
            // Petición POST con seguimiento de progreso
            const response = await api.post('/bulkupload/upload', formData, {
                headers: {
                    'Content-Type': 'multipart/form-data'
                },
                onUploadProgress: (progressEvent) => {
                    const progress = Math.round((progressEvent.loaded * 100) / progressEvent.total);
                    setUploadProgress(progress);
                }
            });

            toast.success('¡Archivo subido correctamente!');
            // Redirigir a la página de detalle para ver el procesamiento en tiempo real
            navigate(`/upload/${response.data.id}`);
        } catch (error) {
            toast.error(error.response?.data?.message || 'Error al subir el archivo');
            setUploading(false);
            setUploadProgress(0);
        }
    };

    /**
     * Convierte bytes a una unidad legible (KB, MB, etc)
     */
    const formatFileSize = (bytes) => {
        if (bytes === 0) return '0 Bytes';
        const k = 1024;
        const sizes = ['Bytes', 'KB', 'MB', 'GB'];
        const i = Math.floor(Math.log(bytes) / Math.log(k));
        return parseFloat((bytes / Math.pow(k, i)).toFixed(2)) + ' ' + sizes[i];
    };

    return (
        <main className="main-content">
            <div className="page-header fade-in">
                <h1 className="page-title">⬆️ Nueva Carga Masiva</h1>
                <p className="page-subtitle">Sube un archivo Excel o CSV para procesarlo</p>
            </div>

            <div className="grid grid-2">
                {/* Zona de Dropzone / Selección */}
                <div className="card slide-up">
                    <h3 style={{ marginBottom: '1.5rem' }}>📂 Seleccionar Archivo</h3>

                    <div
                        {...getRootProps()}
                        className={`dropzone ${isDragActive ? 'active' : ''}`}
                    >
                        <input {...getInputProps()} />

                        {file ? (
                            // Vista cuando ya hay un archivo seleccionado
                            <div>
                                <div className="dropzone-icon">📄</div>
                                <div style={{
                                    fontSize: '1.1rem',
                                    fontWeight: '600',
                                    marginBottom: '0.5rem'
                                }}>
                                    {file.name}
                                </div>
                                <div style={{ color: 'var(--text-muted)' }}>
                                    {formatFileSize(file.size)}
                                </div>
                                <button
                                    type="button"
                                    className="btn btn-secondary"
                                    style={{ marginTop: '1rem' }}
                                    onClick={(e) => {
                                        e.stopPropagation();
                                        setFile(null);
                                    }}
                                >
                                    ❌ Cambiar archivo
                                </button>
                            </div>
                        ) : (
                            // Vista inicial de arrastrar y soltar
                            <>
                                <div className="dropzone-icon">📤</div>
                                <p className="dropzone-text">
                                    {isDragActive
                                        ? '¡Suelta el archivo aquí!'
                                        : 'Arrastra un archivo aquí o haz clic para seleccionar'}
                                </p>
                                <p className="dropzone-hint">
                                    Formatos aceptados: .xlsx, .xls, .csv (máx. 50MB)
                                </p>
                            </>
                        )}
                    </div>

                    {/* Barra de progreso de subida HTTP */}
                    {uploading && (
                        <div className="progress-container" style={{ marginTop: '2rem' }}>
                            <div className="progress-bar">
                                <div
                                    className="progress-fill"
                                    style={{ width: `${uploadProgress}%` }}
                                ></div>
                            </div>
                            <div className="progress-text">
                                <span>Subiendo archivo...</span>
                                <span>{uploadProgress}%</span>
                            </div>
                        </div>
                    )}

                    {/* Botón de acción */}
                    <button
                        type="button"
                        className="btn btn-primary"
                        style={{ width: '100%', marginTop: '1.5rem' }}
                        onClick={handleUpload}
                        disabled={!file || uploading}
                    >
                        {uploading ? (
                            <>
                                <span className="spinner" style={{ width: '20px', height: '20px' }}></span>
                                Subiendo...
                            </>
                        ) : (
                            '🚀 Iniciar Carga'
                        )}
                    </button>
                </div>

                {/* Sección informativa / Instrucciones */}
                <div className="card slide-up" style={{ animationDelay: '0.1s' }}>
                    <h3 style={{ marginBottom: '1.5rem' }}>📋 Instrucciones</h3>

                    <div style={{ color: 'var(--text-secondary)' }}>
                        <div style={{
                            display: 'flex',
                            gap: '12px',
                            marginBottom: '1.5rem',
                            padding: '1rem',
                            background: 'rgba(255,255,255,0.03)',
                            borderRadius: 'var(--border-radius-md)'
                        }}>
                            <span style={{ fontSize: '1.5rem' }}>1️⃣</span>
                            <div>
                                <strong style={{ color: 'var(--text-primary)' }}>Prepara tu archivo</strong>
                                <p style={{ fontSize: '0.9rem', marginTop: '4px' }}>
                                    Asegúrate de que la primera fila contenga los encabezados de las columnas.
                                </p>
                            </div>
                        </div>

                        <div style={{
                            display: 'flex',
                            gap: '12px',
                            marginBottom: '1.5rem',
                            padding: '1rem',
                            background: 'rgba(255,255,255,0.03)',
                            borderRadius: 'var(--border-radius-md)'
                        }}>
                            <span style={{ fontSize: '1.5rem' }}>2️⃣</span>
                            <div>
                                <strong style={{ color: 'var(--text-primary)' }}>Sube el archivo</strong>
                                <p style={{ fontSize: '0.9rem', marginTop: '4px' }}>
                                    Arrastra o selecciona tu archivo Excel (.xlsx, .xls) o CSV.
                                </p>
                            </div>
                        </div>

                        <div style={{
                            display: 'flex',
                            gap: '12px',
                            marginBottom: '1.5rem',
                            padding: '1rem',
                            background: 'rgba(255,255,255,0.03)',
                            borderRadius: 'var(--border-radius-md)'
                        }}>
                            <span style={{ fontSize: '1.5rem' }}>3️⃣</span>
                            <div>
                                <strong style={{ color: 'var(--text-primary)' }}>Procesamiento</strong>
                                <p style={{ fontSize: '0.9rem', marginTop: '4px' }}>
                                    El sistema procesará cada fila automáticamente. Recibirás una notificación al terminar.
                                </p>
                            </div>
                        </div>

                        <div style={{
                            display: 'flex',
                            gap: '12px',
                            padding: '1rem',
                            background: 'rgba(102, 126, 234, 0.1)',
                            borderRadius: 'var(--border-radius-md)',
                            border: '1px solid rgba(102, 126, 234, 0.3)'
                        }}>
                            <span style={{ fontSize: '1.5rem' }}>💡</span>
                            <div>
                                <strong style={{ color: 'var(--primary)' }}>Consejo</strong>
                                <p style={{ fontSize: '0.9rem', marginTop: '4px' }}>
                                    Para archivos grandes, el procesamiento puede tomar varios minutos.
                                    Puedes cerrar esta página y volver más tarde.
                                </p>
                            </div>
                        </div>
                    </div>
                </div>
            </div>
        </main>
    );
};

export default UploadPage;
