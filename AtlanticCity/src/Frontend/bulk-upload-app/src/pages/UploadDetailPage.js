import React, { useState, useEffect } from 'react';
import { useParams, Link } from 'react-router-dom';
import api from '../services/api';
import toast from 'react-hot-toast';

/**
 * Página de Detalle de Carga
 * Muestra el resumen (estadísticas) y los registros individuales de una carga masiva.
 * Incluye funcionalidad de refresco en tiempo real mientras la carga se procesa.
 */
const UploadDetailPage = () => {
    // Obtenemos el ID de la carga de la URL
    const { id } = useParams();

    // ESTADOS
    const [upload, setUpload] = useState(null);           // Resumen de la carga (cabecera)
    const [records, setRecords] = useState([]);           // Lista de filas procesadas (items)
    const [loading, setLoading] = useState(true);          // Carga inicial de la página
    const [showOnlyFailed, setShowOnlyFailed] = useState(false); // Filtro de errores
    const [recordsPagination, setRecordsPagination] = useState({ // Paginación de los registros
        pageNumber: 1,
        pageSize: 20,
        totalCount: 0,
        totalPages: 0
    });

    /**
     * Obtiene el resumen de la carga (totales de éxitos, fallos, estado actual)
     */
    const fetchUpload = async () => {
        try {
            const response = await api.get(`/bulkupload/${id}`);
            setUpload(response.data);
        } catch (error) {
            toast.error('Error al cargar los detalles');
        }
    };

    /**
     * Obtiene los registros (filas) procesados de esta carga
     * @param {number} page Página solicitada
     */
    const fetchRecords = async (page = 1) => {
        try {
            const response = await api.get(`/bulkupload/${id}/records`, {
                params: {
                    pageNumber: page,
                    pageSize: recordsPagination.pageSize,
                    onlyFailed: showOnlyFailed || null // Filtra si el usuario activó el checkbox
                }
            });

            setRecords(response.data.items || []);
            setRecordsPagination({
                ...recordsPagination,
                pageNumber: response.data.pageNumber,
                totalCount: response.data.totalCount,
                totalPages: response.data.totalPages
            });
        } catch (error) {
            console.error('Error loading records:', error);
        }
    };

    /**
     * EFECTO DE CARGA INICIAL Y POLLING
     * Si la carga aún está en "Processing", refresca automáticamente cada 5 segundos.
     */
    useEffect(() => {
        const loadData = async () => {
            setLoading(true);
            await fetchUpload();
            await fetchRecords();
            setLoading(false);
        };

        loadData();

        // Refrescar automáticamente (Polling) si está en proceso o pendiente
        const interval = setInterval(() => {
            if (upload && (upload.status === 'Processing' || upload.status === 'Pending')) {
                fetchUpload();
                fetchRecords(recordsPagination.pageNumber);
            }
        }, 5000);

        return () => clearInterval(interval);
        // eslint-disable-next-line react-hooks/exhaustive-deps
    }, [id, upload?.status]);

    /**
     * EFECTO PARA FILTRADO
     * Cuando el usuario cambia el checkbox de "Solo errores", recargamos desde la pág 1.
     */
    useEffect(() => {
        if (!loading) fetchRecords(1);
        // eslint-disable-next-line react-hooks/exhaustive-deps
    }, [showOnlyFailed]);

    /**
     * Obtiene configuración visual según el estado
     */
    const getStatusInfo = (status) => {
        const info = {
            Pending: { class: 'badge-pending', icon: '⏳', text: 'Pendiente', color: '#f2994a' },
            Processing: { class: 'badge-processing', icon: '⚙️', text: 'Procesando', color: '#667eea' },
            Completed: { class: 'badge-completed', icon: '✅', text: 'Completado', color: '#38ef7d' },
            Failed: { class: 'badge-failed', icon: '❌', text: 'Fallido', color: '#f45c43' }
        };
        return info[status] || info.Pending;
    };

    const formatDate = (dateString) => {
        return new Date(dateString).toLocaleString('es-ES', {
            year: 'numeric', month: 'long', day: 'numeric',
            hour: '2-digit', minute: '2-digit', second: '2-digit'
        });
    };

    // Pantalla de carga inicial
    if (loading && !upload) {
        return (
            <main className="main-content" style={{ display: 'flex', alignItems: 'center', justifyContent: 'center', minHeight: '50vh' }}>
                <div className="spinner"></div>
            </main>
        );
    }

    // Caso: No existe la carga o ID inválido
    if (!upload) {
        return (
            <main className="main-content">
                <div className="card" style={{ textAlign: 'center', padding: '3rem' }}>
                    <div style={{ fontSize: '4rem', marginBottom: '1rem' }}>🔍</div>
                    <h2>Carga no encontrada</h2>
                    <p style={{ color: 'var(--text-muted)', marginBottom: '1.5rem' }}>No se encontró la carga con el ID especificado</p>
                    <Link to="/dashboard" className="btn btn-primary">← Volver al Dashboard</Link>
                </div>
            </main>
        );
    }

    // Cálculos de UI
    const statusInfo = getStatusInfo(upload.status);
    const progressPercentage = upload.totalRecords > 0
        ? Math.round((upload.processedRecords + upload.failedRecords) / upload.totalRecords * 100)
        : 0;

    return (
        <main className="main-content">
            {/* Cabecera con título y estado */}
            <div className="page-header fade-in" style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start' }}>
                <div>
                    <Link to="/dashboard" style={{ color: 'var(--text-muted)', textDecoration: 'none', display: 'inline-flex', alignItems: 'center', gap: '4px', marginBottom: '0.5rem' }}>
                        ← Volver al Dashboard
                    </Link>
                    <h1 className="page-title">📄 {upload.fileName}</h1>
                    <p className="page-subtitle">ID: {upload.id}</p>
                </div>
                <span className={`badge ${statusInfo.class}`} style={{ fontSize: '1rem', padding: '10px 20px' }}>
                    {statusInfo.icon} {statusInfo.text}
                </span>
            </div>

            {/* Cuadros de Estadísticas (Resumen) */}
            <div className="stats-grid slide-up" style={{ marginBottom: '2rem' }}>
                <div className="stat-card">
                    <div className="stat-value">{upload.totalRecords}</div>
                    <div className="stat-label">Total Registros</div>
                </div>
                <div className="stat-card">
                    <div className="stat-value success">{upload.processedRecords}</div>
                    <div className="stat-label">Exitosos</div>
                </div>
                <div className="stat-card">
                    <div className="stat-value danger">{upload.failedRecords}</div>
                    <div className="stat-label">Fallidos</div>
                </div>
                <div className="stat-card">
                    <div className="stat-value">{progressPercentage}%</div>
                    <div className="stat-label">Progreso</div>
                </div>
            </div>

            {/* Barra de Progreso Visual (Solo se muestra mientras procesa) */}
            {(upload.status === 'Processing' || upload.status === 'Pending') && (
                <div className="card slide-up" style={{ marginBottom: '2rem' }}>
                    <h3 style={{ marginBottom: '1rem' }}>⚙️ Procesamiento en curso...</h3>
                    <div className="progress-container">
                        <div className="progress-bar" style={{ height: '12px' }}>
                            <div className="progress-fill" style={{ width: `${progressPercentage}%` }}></div>
                        </div>
                        <div className="progress-text">
                            <span>{upload.processedRecords + upload.failedRecords} de {upload.totalRecords} registros</span>
                            <span>{progressPercentage}%</span>
                        </div>
                    </div>
                </div>
            )}

            {/* Detalle del error global (si el archivo falló completamente) */}
            {upload.errorDetails && (
                <div className="card slide-up" style={{ marginBottom: '2rem', border: '1px solid rgba(244, 92, 67, 0.3)', background: 'rgba(244, 92, 67, 0.1)' }}>
                    <h3 style={{ color: '#f45c43', marginBottom: '1rem' }}>❌ Error</h3>
                    <p style={{ color: 'var(--text-secondary)' }}>{upload.errorDetails}</p>
                </div>
            )}

            {/* Tabla de Registros Individuales */}
            <div className="card slide-up">
                <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '1.5rem' }}>
                    <h3>📋 Registros Procesados</h3>
                    {/* Filtro para ver solo los que fallaron */}
                    <div style={{ display: 'flex', alignItems: 'center', gap: '1rem' }}>
                        <label style={{ display: 'flex', alignItems: 'center', gap: '8px', cursor: 'pointer' }}>
                            <input
                                type="checkbox"
                                checked={showOnlyFailed}
                                onChange={(e) => setShowOnlyFailed(e.target.checked)}
                                style={{ width: '18px', height: '18px', accentColor: 'var(--primary)' }}
                            />
                            <span style={{ color: 'var(--text-secondary)' }}>Solo errores</span>
                        </label>
                    </div>
                </div>

                {records.length === 0 ? (
                    <div style={{ textAlign: 'center', padding: '2rem', color: 'var(--text-muted)' }}>
                        {showOnlyFailed ? 'No hay registros con error' : 'Aún no hay registros procesados'}
                    </div>
                ) : (
                    <>
                        <div className="table-container">
                            <table className="table">
                                <thead>
                                    <tr>
                                        <th># Fila</th>
                                        <th>Estado</th>
                                        <th>Contenido Raw</th>
                                        <th>Mensaje de Error</th>
                                    </tr>
                                </thead>
                                <tbody>
                                    {records.map((record) => (
                                        <tr key={record.id}>
                                            <td style={{ fontWeight: '500' }}>{record.rowNumber}</td>
                                            <td>
                                                {record.isSuccess ? (
                                                    <span className="badge badge-completed">✅ OK</span>
                                                ) : (
                                                    <span className="badge badge-failed">❌ Error</span>
                                                )}
                                            </td>
                                            <td>
                                                <code style={{ fontSize: '0.8rem', background: 'rgba(255,255,255,0.05)', padding: '4px 8px', borderRadius: '4px', maxWidth: '400px', display: 'block', overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' }}>
                                                    {record.data}
                                                </code>
                                            </td>
                                            <td style={{ color: '#f45c43', fontSize: '0.9rem' }}>
                                                {record.errorMessage || '-'}
                                            </td>
                                        </tr>
                                    ))}
                                </tbody>
                            </table>
                        </div>

                        {/* Paginación de Registros */}
                        {recordsPagination.totalPages > 1 && (
                            <div style={{ display: 'flex', justifyContent: 'center', gap: '8px', marginTop: '1.5rem' }}>
                                <button className="btn btn-secondary" disabled={recordsPagination.pageNumber === 1} onClick={() => fetchRecords(recordsPagination.pageNumber - 1)}>← Anterior</button>
                                <span style={{ padding: '12px 24px', color: 'var(--text-secondary)' }}>Página {recordsPagination.pageNumber} de {recordsPagination.totalPages}</span>
                                <button className="btn btn-secondary" disabled={recordsPagination.pageNumber === recordsPagination.totalPages} onClick={() => fetchRecords(recordsPagination.pageNumber + 1)}>Siguiente →</button>
                            </div>
                        )}
                    </>
                )}
            </div>
        </main>
    );
};

export default UploadDetailPage;
