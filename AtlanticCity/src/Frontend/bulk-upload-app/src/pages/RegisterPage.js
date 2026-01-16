import React, { useState } from 'react';
import { Link } from 'react-router-dom';
import { useAuth } from '../context/AuthContext';
import toast from 'react-hot-toast';

/**
 * Página de Registro de Usuario
 * Permite a nuevos usuarios crear una cuenta en el sistema.
 */
const RegisterPage = () => {
    // ESTADOS LOCALES
    const [name, setName] = useState('');               // Nombre completo del usuario
    const [email, setEmail] = useState('');             // Correo electrónico
    const [password, setPassword] = useState('');       // Contraseña
    const [confirmPassword, setConfirmPassword] = useState(''); // Confirmación para evitar errores
    const [loading, setLoading] = useState(false);      // Estado de carga para el botón de registro

    // Obtener la función register del contexto de autenticación
    const { register } = useAuth();

    /**
     * Maneja el proceso de registro
     * @param {Event} e Evento de formulario
     */
    const handleSubmit = async (e) => {
        e.preventDefault();

        // VALIDACIONES PREVIAS (Para no llamar al servidor innecesariamente)
        if (password !== confirmPassword) {
            toast.error('Las contraseñas no coinciden');
            return;
        }

        if (password.length < 6) {
            toast.error('La contraseña debe tener al menos 6 caracteres');
            return;
        }

        setLoading(true);

        // Llamada al contexto para registrar al usuario
        const result = await register(email, password, name);

        if (result.success) {
            toast.success('¡Cuenta creada exitosamente!');
            // Al tener éxito, el AuthContext actualiza el token y App.js nos redirige.
        } else {
            // Mostrar error (ej: usuario ya existe)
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
                {/* Cabecera del formulario */}
                <div className="card-header" style={{ textAlign: 'center' }}>
                    <div className="logo-icon" style={{
                        width: '60px',
                        height: '60px',
                        fontSize: '28px',
                        margin: '0 auto 1rem'
                    }}>
                        📊
                    </div>
                    <h1 className="card-title">Crear Cuenta</h1>
                    <p className="card-subtitle">Únete a Atlantic City</p>
                </div>

                {/* Formulario de registro */}
                <form onSubmit={handleSubmit}>
                    <div className="input-group">
                        <label className="input-label">Nombre</label>
                        <input
                            type="text"
                            className="input"
                            placeholder="Tu nombre"
                            value={name}
                            onChange={(e) => setName(e.target.value)}
                            required
                        />
                    </div>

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

                    <div className="input-group">
                        <label className="input-label">Confirmar Contraseña</label>
                        <input
                            type="password"
                            className="input"
                            placeholder="••••••••"
                            value={confirmPassword}
                            onChange={(e) => setConfirmPassword(e.target.value)}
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
                                Creando cuenta...
                            </>
                        ) : (
                            '✨ Crear Cuenta'
                        )}
                    </button>
                </form>

                {/* Link para volver al login */}
                <div style={{
                    textAlign: 'center',
                    marginTop: '1.5rem',
                    paddingTop: '1.5rem',
                    borderTop: '1px solid var(--glass-border)'
                }}>
                    <span style={{ color: 'var(--text-muted)' }}>
                        ¿Ya tienes cuenta?{' '}
                        <Link to="/login" style={{
                            color: 'var(--primary)',
                            textDecoration: 'none',
                            fontWeight: '600'
                        }}>
                            Inicia Sesión
                        </Link>
                    </span>
                </div>
            </div>
        </div>
    );
};

export default RegisterPage;
