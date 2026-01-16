import React, { useState } from 'react';
import { Link } from 'react-router-dom';
import { useAuth } from '../context/AuthContext';
import toast from 'react-hot-toast';

/**
 * Página de Inicio de Sesión (Login)
 * Permite a los usuarios autenticarse en el sistema.
 */
const LoginPage = () => {
    // ESTADOS LOCALES
    const [email, setEmail] = useState('');         // Almacena el correo ingresado
    const [password, setPassword] = useState('');   // Almacena la contraseña ingresada
    const [loading, setLoading] = useState(false);  // Controla el estado de carga del botón

    // Obtener la función login del contexto de autenticación
    const { login } = useAuth();

    /**
     * Maneja el envío del formulario de login
     * @param {Event} e Evento de formulario
     */
    const handleSubmit = async (e) => {
        e.preventDefault();
        setLoading(true);

        // Llamada al servicio de login (AuthContext.js)
        const result = await login(email, password);

        if (result.success) {
            toast.success('¡Bienvenido!');
            // La redirección al dashboard se maneja automáticamente en App.js
            // cuando el estado isAuthenticated cambia.
        } else {
            // Mostrar mensaje de error proveniente del backend
            toast.error(result.error);
        }

        setLoading(false);
    };

    return (
        <div className="main-content" style={{
            display: 'flex',
            alignItems: 'center',
            justifyContent: 'center',
            minHeight: '100vh'
        }}>
            <div className="card slide-up" style={{ maxWidth: '450px', width: '100%' }}>
                {/* Cabecera del login: Logo y Títulos */}
                <div className="card-header" style={{ textAlign: 'center' }}>
                    <div className="logo-icon" style={{
                        width: '60px',
                        height: '60px',
                        fontSize: '28px',
                        margin: '0 auto 1rem'
                    }}>
                        📊
                    </div>
                    <h1 className="card-title">Atlantic City</h1>
                    <p className="card-subtitle">Sistema de Carga Masiva</p>
                </div>

                {/* Formulario de entrada */}
                <form onSubmit={handleSubmit}>
                    <div className="input-group">
                        <label className="input-label">Email</label>
                        <input
                            type="email"
                            className="input"
                            placeholder="tu@email.com"
                            value={email}
                            onChange={(e) => setEmail(e.target.value)}
                            required
                        />
                    </div>

                    <div className="input-group">
                        <label className="input-label">Contraseña</label>
                        <input
                            type="password"
                            className="input"
                            placeholder="••••••••"
                            value={password}
                            onChange={(e) => setPassword(e.target.value)}
                            required
                        />
                    </div>

                    <button
                        type="submit"
                        className="btn btn-primary"
                        style={{ width: '100%', marginTop: '1rem' }}
                        disabled={loading}
                    >
                        {loading ? (
                            <>
                                <span className="spinner" style={{ width: '20px', height: '20px' }}></span>
                                Ingresando...
                            </>
                        ) : (
                            '🚀 Iniciar Sesión'
                        )}
                    </button>
                </form>

                {/* Link para registro si no tiene cuenta */}
                <div style={{
                    textAlign: 'center',
                    marginTop: '1.5rem',
                    paddingTop: '1.5rem',
                    borderTop: '1px solid var(--glass-border)'
                }}>
                    <span style={{ color: 'var(--text-muted)' }}>
                        ¿No tienes cuenta?{' '}
                        <Link to="/register" style={{
                            color: 'var(--primary)',
                            textDecoration: 'none',
                            fontWeight: '600'
                        }}>
                            Regístrate
                        </Link>
                    </span>
                </div>
            </div>
        </div>
    );
};

export default LoginPage;
