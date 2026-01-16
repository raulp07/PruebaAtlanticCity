import React, { useState, useEffect } from 'react';
import { Link } from 'react-router-dom';
import api from '../services/api';
import toast from 'react-hot-toast';

/**
 * Dashboard principal que muestra el historial de cargas del usuario.
 */
const DashboardPage = () => {
    // ESTADOS LOCALES
    const [uploads, setUploads] = useState([]);    // Lista de cargas masivas
    const [loading, setLoading] = useState(true);   // Estado de carga inicial
    const [pagination, setPagination] = useState({  // Control de paginación
        pageNumber: 1,
        pageSize: 10,
        totalCount: 0,
        totalPages: 0
    });

    /**
     * Obtiene las cargas del servidor (paginado)
     * @param {number} page Número de página a solicitar
     */
    const fetchUploads = async (page = 1) => {
        try {
            setLoading(true);
            const response = await api.get('/bulkupload/my-uploads', {
                params: { pageNumber: page, pageSize: pagination.pageSize }
            });

            // Actualizar lista y datos de paginación con la respuesta del API
            setUploads(response.data.items || []);
            setPagination({
                pageNumber: response.data.pageNumber,
                pageSize: response.data.pageSize,
                totalCount: response.data.totalCount,
                totalPages: response.data.totalPages
            });
        } catch (error) {
            toast.error('Error al cargar las cargas');
        } finally {
            setLoading(false);
        }
    };

    /**
     * EFECTO INICIAL Y POLLING
     * Al montar el componente, carga los datos y establece un intervalo de refresco
     */
    useEffect(() => {
        fetchUploads();

        // POLLING: Refrescar cada 10 segundos automáticamente si hay cargas
        // que todavía están siendo procesadas por el Worker de backend.
        const interval = setInterval(() => {
            const hasProcessing = uploads.some(u => u.status === 'Processing' || u.status === 'Pending');
            if (hasProcessing) {
                // Solo refresca si el usuario está en la página y hay procesos activos
                fetchUploads(pagination.pageNumber);
            }
        }, 10000);

        // Limpiar intervalo al salir de la página
        return () => clearInterval(interval);
    }, [uploads, pagination.pageNumber]); // Se re-evalúa cuando cambian estos valores

    /**
     * Retorna una etiqueta visual (badge) según el estado de la carga
     * @param {string} status Estado ("Pending", "Processing", "Completed", "Failed")
     */
    const getStatusBadge = (status) => {
        const badges = {
            Pending: { class: 'badge-pending', icon: '⏳', text: 'Pendiente' },
            Processing: { class: 'badge-processing', icon: '⚙️', text: 'Procesando' },
            Completed: { class: 'badge-completed', icon: '✅', text: 'Completado' },
            Failed: { class: 'badge-failed', icon: '❌', text: 'Fallido' }
        };
        const badge = badges[status] || badges.Pending;
        return (
            <span className={`badge ${badge.class}`}>
                {badge.icon} {badge.text}
            </span>
        );
    };

    /**
     * Formatea una fecha de string ISO a formato local legible
     */
    const formatDate = (dateString) => {
        return new Date(dateString).toLocaleString('es-ES', {
            year: 'numeric',
            month: 'short',
            day: 'numeric',
            hour: '2-digit',
            minute: '2-digit'
        });
    };

    return (
        <main className="main-content">
            {/* Cabecera de la página */}
            <div className="page-header fade-in">
                <h1 className="page-title">📋 Mis Cargas Masivas</h1>
                <p className="page-subtitle">Historial de archivos procesados</p>
            </div>

            {/* Estadísticas rápidas (Cards superiores) */}
            <div className="stats-grid slide-up">
                <div className="stat-card">
                    <div className="stat-value">{pagination.totalCount}</div>
                    <div className="stat-label">Total Cargas</div>
                </div>
                <div className="stat-card">
                    <div className="stat-value success">
                        {uploads.filter(u => u.status === 'Completed').length}
                    </div>
                    <div className="stat-label">Completadas</div>
                </div>
                <div className="stat-card">
                    <div className="stat-value" style={{
                        background: 'var(--warning-gradient)',
                        WebkitBackgroundClip: 'text',
                        WebkitTextFillColor: 'transparent'
                    }}>
                        {uploads.filter(u => u.status === 'Processing').length}
                    </div>
                    <div className="stat-label">En Proceso</div>
                </div>
                <div className="stat-card">
                    <div className="stat-value danger">
                        {uploads.filter(u => u.status === 'Failed').length}
                    </div>
                    <div className="stat-label">Fallidas</div>
                </div>
            </div>

            {/* Contenedor de la Tabla Principal */}
            <div className="card slide-up" style={{ animationDelay: '0.1s' }}>
                {loading && uploads.length === 0 ? (
                    // Estado de Carga
                    <div style={{ textAlign: 'center', padding: '3rem' }}>
                        <div className="spinner" style={{ margin: '0 auto' }}></div>
                        <p style={{ marginTop: '1rem', color: 'var(--text-muted)' }}>Cargando...</p>
                    </div>
                ) : uploads.length === 0 ? (
                    // Estado Vacío
                    <div style={{ textAlign: 'center', padding: '3rem' }}>
                        <div style={{ fontSize: '4rem', marginBottom: '1rem' }}>📭</div>
                        <h3>No tienes cargas aún</h3>
                        <p style={{ color: 'var(--text-muted)', marginBottom: '1.5rem' }}>
                            Comienza subiendo tu primer archivo Excel
                        </p>
                        <Link to="/upload" className="btn btn-primary">
                            ⬆️ Nueva Carga
                        </Link>
                    </div>
                ) : (
                    // Mostrar Tabla con Datos
                    <>
                        <div className="table-container">
                            <table className="table">
                                <thead>
                                    <tr>
                                        <th>Archivo</th>
                                        <th>Estado</th>
                                        <th>Progreso</th>
                                        <th>Fecha</th>
                                        <th>Acciones</th>
                                    </tr>
                                </thead>
                                <tbody>
                                    {uploads.map((upload) => (
                                        <tr key={upload.id}>
                                            <td>
                                                {/* Información del archivo */}
                                                <div style={{ display: 'flex', alignItems: 'center', gap: '10px' }}>
                                                    <span style={{ fontSize: '1.5rem' }}>📄</span>
                                                    <div>
                                                        <div style={{ fontWeight: '500' }}>{upload.fileName}</div>
                                                        <div style={{ fontSize: '0.8rem', color: 'var(--text-muted)' }}>
                                                            ID: {upload.id.substring(0, 8)}...
                                                        </div>
                                                    </div>
                                                </div>
                                            </td>
                                            <td>{getStatusBadge(upload.status)}</td>
                                            <td>
                                                {/* Mini-barra de progreso por cada fila */}
                                                {upload.totalRecords > 0 && (
                                                    <div>
                                                        <div className="progress-bar" style={{ width: '120px' }}>
                                                            <div
                                                                className="progress-fill"
                                                                style={{ width: `${upload.progressPercentage}%` }}
                                                            ></div>
                                                        </div>
                                                        <div style={{
                                                            fontSize: '0.75rem',
                                                            color: 'var(--text-muted)',
                                                            marginTop: '4px'
                                                        }}>
                                                            {upload.processedRecords + upload.failedRecords} / {upload.totalRecords}
                                                        </div>
                                                    </div>
                                                )}
                                            </td>
                                            <td style={{ color: 'var(--text-secondary)', fontSize: '0.9rem' }}>
                                                {formatDate(upload.createdAt)}
                                            </td>
                                            <td>
                                                {/* Botón para entrar al detalle */}
                                                <Link
                                                    to={`/upload/${upload.id}`}
                                                    className="btn btn-secondary"
                                                    style={{ padding: '8px 16px', fontSize: '0.85rem' }}
                                                >
                                                    👁️ Ver Detalles
                                                </Link>
                                            </td>
                                        </tr>
                                    ))}
                                </tbody>
                            </table>
                        </div>

                        {/* Controles de Paginación */}
                        {pagination.totalPages > 1 && (
                            <div style={{
                                display: 'flex',
                                justifyContent: 'center',
                                gap: '8px',
                                marginTop: '1.5rem'
                            }}>
                                <button
                                    className="btn btn-secondary"
                                    disabled={pagination.pageNumber === 1}
                                    onClick={() => fetchUploads(pagination.pageNumber - 1)}
                                >
                                    ← Anterior
                                </button>
                                <span style={{
                                    padding: '12px 24px',
                                    color: 'var(--text-secondary)'
                                }}>
                                    Página {pagination.pageNumber} de {pagination.totalPages}
                                </span>
                                <button
                                    className="btn btn-secondary"
                                    disabled={pagination.pageNumber === pagination.totalPages}
                                    onClick={() => fetchUploads(pagination.pageNumber + 1)}
                                >
                                    Siguiente →
                                </button>
                            </div>
                        )}
                    </>
                )}
            </div>
        </main>
    );
};

export default DashboardPage;
