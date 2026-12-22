
import { useState } from 'react'
import api from './services/api'

import OwnerDashboard from './pages/dashboards/OwnerDashboard'
import ParkingDashboard from './pages/dashboards/ParkingDashboard'
import SecurityDashboard from './pages/dashboards/SecurityDashboard'
import MarketingDashboard from './pages/dashboards/MarketingDashboard'
import TechnicalDashboard from './pages/dashboards/TechnicalDashboard'
import MallManagerDashboard from './pages/dashboards/MallManagerDashboard'

import AdminManagement from './pages/AdminManagement'
import ShopsManagement from './pages/ShopsManagement'

import './App.css'

// Select the dashboard when an admin has multiple roles.
const dashboardPriority = [
  'mallowner',
  'mallmanager',
  'parkingmanager',
  'securityofficer',
  'marketingmanager',
  'technicalofficer'
]

function App() {
  const [activePage, setActivePage] = useState('Dashboard')
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [loading, setLoading] = useState(false)
  const [error, setError] = useState('')

  const [admin, setAdmin] = useState(() => {
    const savedAdmin = sessionStorage.getItem('adminUser')
    const token = sessionStorage.getItem('accessToken')

    if (!savedAdmin || !token) return null

    try {
      return JSON.parse(savedAdmin)
    } catch {
      sessionStorage.removeItem('adminUser')
      sessionStorage.removeItem('accessToken')
      return null
    }
  })

  const handleLogin = async (e) => {
    e.preventDefault()

    setLoading(true)
    setError('')

    try {
      const response = await api.post('/auth/login', {
        email,
        password
      })

      const data = response.data

      const adminData = {
        email: data.email,
        fullName: data.fullName,
        roles: data.roles || [],
        permissions: data.permissions || []
      }

      sessionStorage.setItem('accessToken', data.accessToken)
      sessionStorage.setItem('adminUser', JSON.stringify(adminData))

      setAdmin(adminData)
      setActivePage('Dashboard')
      setPassword('')
    } catch (err) {
      setError(
        err.response?.data?.message ||
        'Unable to connect to the Admin API.'
      )
    } finally {
      setLoading(false)
    }
  }

  const handleLogout = () => {
    sessionStorage.removeItem('accessToken')
    sessionStorage.removeItem('adminUser')

    setAdmin(null)
    setEmail('')
    setPassword('')
    setError('')
    setActivePage('Dashboard')
  }

  const hasPermission = (permission) =>
    admin?.permissions?.includes(permission)

  // Identify the correct dashboard using the admin's roles.
  const getDashboard = () => {
    const userRoles = (admin?.roles || []).map(role =>
      String(role).trim().toLowerCase()
    )

    const selectedRole = dashboardPriority.find(role =>
      userRoles.includes(role)
    )

    switch (selectedRole) {
      case 'mallowner':
        return <OwnerDashboard admin={admin} />

      case 'mallmanager':
        return <MallManagerDashboard admin={admin} />

      case 'parkingmanager':
        return <ParkingDashboard admin={admin} />

      case 'securityofficer':
        return <SecurityDashboard admin={admin} />

      case 'marketingmanager':
        return <MarketingDashboard admin={admin} />

      case 'technicalofficer':
        return <TechnicalDashboard admin={admin} />

      default:
        return (
          <main className="dashboard-content">
            <h1 className="dashboard-title">Dashboard Access</h1>
            <p className="dashboard-subtitle">
              Your account does not have an assigned dashboard role.
              Please contact the Mall Owner.
            </p>
          </main>
        )
    }
  }

  if (admin) {
    return (
      <div className="app-layout">
        <header className="dashboard-header">
          <div className="header-brand">
            <div className="brand-icon">S</div>
            <h2>SmartMall Admin</h2>
          </div>

          <div className="header-user">
            <div className="user-info">
              <strong>{admin.fullName}</strong>
              <span>{admin.roles?.join(', ')}</span>
            </div>

            <button
              className="logout-button"
              onClick={handleLogout}
            >
              Logout
            </button>
          </div>
        </header>

        <div className="dashboard-navigation">
          <button
            onClick={() => setActivePage('Dashboard')}
            className={activePage === 'Dashboard' ? 'active' : ''}
          >
            Dashboard
          </button>

          {hasPermission('admins.view') && (
            <button
              onClick={() => setActivePage('Admin Management')}
              className={activePage === 'Admin Management' ? 'active' : ''}
            >
              Admin Management
            </button>
          )}

          {hasPermission('shops.view') && (
            <button
              onClick={() => setActivePage('Shops Management')}
              className={activePage === 'Shops Management' ? 'active' : ''}
            >
              Shops Management
            </button>
          )}
        </div>

        {activePage === 'Dashboard' && getDashboard()}

        {activePage === 'Admin Management' &&
          hasPermission('admins.view') && (
            <AdminManagement />
          )}

        {activePage === 'Shops Management' &&
          hasPermission('shops.view') && (
            <ShopsManagement />
          )}
      </div>
    )
  }

  return (
    <div className="login-container">
      <div className="login-card">
        <div className="brand">
          <div className="login-brand-icon">S</div>
          <h1>SmartMall</h1>
          <p>Administration Portal</p>
        </div>

        <div className="login-heading">
          <h2>Welcome back</h2>
          <p>Sign in to manage your mall operations.</p>
        </div>

        <form onSubmit={handleLogin}>
          <label htmlFor="email">Email Address</label>

          <input
            id="email"
            type="email"
            placeholder="Enter your email"
            value={email}
            onChange={(e) => setEmail(e.target.value)}
            required
          />

          <label htmlFor="password">Password</label>

          <input
            id="password"
            type="password"
            placeholder="Enter your password"
            value={password}
            onChange={(e) => setPassword(e.target.value)}
            required
          />

          {error && (
            <p className="login-error">{error}</p>
          )}

          <button type="submit" disabled={loading}>
            {loading ? 'Signing in...' : 'Sign In'}
          </button>
        </form>

        <p className="footer-text">
          SmartMall Admin Management System
        </p>
      </div>
    </div>
  )
}

export default App
