import React from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { useAuth } from '../context/AuthContext';

const Header = () => {
    const { user, logout } = useAuth();
    const navigate = useNavigate();

    const handleLogout = () => {
        logout();
        navigate('/login');
    };

    return (
        <header className="header">
            <div className="header-content">
                <Link to="/dashboard" className="logo">
                    <div className="logo-icon">📊</div>
                    <span className="logo-text">Atlantic City</span>
                </Link>

                <nav style={{ display: 'flex', alignItems: 'center', gap: '1rem' }}>
                    <Link to="/dashboard" className="btn btn-secondary">
                        📋 Mis Cargas
                    </Link>
                    <Link to="/upload" className="btn btn-primary">
                        ⬆️ Nueva Carga
                    </Link>

                    <div style={{
                        display: 'flex',
                        alignItems: 'center',
                        gap: '1rem',
                        marginLeft: '1rem',
                        paddingLeft: '1rem',
                        borderLeft: '1px solid var(--glass-border)'
                    }}>
                        <span style={{ color: 'var(--text-secondary)' }}>
                            Hola, <strong>{user?.name}</strong>
                        </span>
                        <button onClick={handleLogout} className="btn btn-secondary">
                            🚪 Salir
                        </button>
                    </div>
                </nav>
            </div>
        </header>
    );
};

export default Header;
