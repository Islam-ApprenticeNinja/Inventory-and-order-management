import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Shield, UserCheck } from 'lucide-react'
import { authApi } from '@/api/endpoints'
import { extractErrorMessage } from '@/api/client'
import { useAuth } from '@/context/AuthContext'
import { formatDate } from '@/lib/utils'
import { AlertBanner, Badge, Button, Card, CardContent, CardHeader, CardTitle } from '@/components/ui/primitives'

export function SettingsPage() {
  const { user, isAdmin } = useAuth()
  const queryClient = useQueryClient()
  const [banner, setBanner] = useState<{ type: 'error' | 'success'; message: string } | null>(null)

  const { data: users = [] } = useQuery({
    queryKey: ['admin-users'],
    queryFn: authApi.users,
    enabled: isAdmin,
  })

  const updateAccess = useMutation({
    mutationFn: ({ id, role, isActive }: { id: number; role: number; isActive: boolean }) =>
      authApi.updateUserAccess(id, { role, isActive }),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['admin-users'] })
      setBanner({ type: 'success', message: 'User access updated.' })
    },
    onError: (err) => setBanner({ type: 'error', message: extractErrorMessage(err) }),
  })

  return (
    <div className="space-y-6">
      <div>
        <h2 className="text-lg font-semibold text-slate-900">Account &amp; Workspace Settings</h2>
        <p className="text-xs text-slate-500">Review your signed-in profile and manage team permissions</p>
      </div>

      {banner && <AlertBanner type={banner.type} message={banner.message} onDismiss={() => setBanner(null)} />}

      <Card>
        <CardHeader>
          <CardTitle>My Profile</CardTitle>
          <Badge variant="info">{user?.role}</Badge>
        </CardHeader>
        <CardContent className="grid gap-4 sm:grid-cols-3 text-sm">
          <div>
            <p className="text-xs text-slate-500">Full Name</p>
            <p className="font-medium text-slate-900 mt-1">{user?.fullName}</p>
          </div>
          <div>
            <p className="text-xs text-slate-500">Email</p>
            <p className="font-medium text-slate-900 mt-1">{user?.email}</p>
          </div>
          <div>
            <p className="text-xs text-slate-500">Member Since</p>
            <p className="font-medium text-slate-900 mt-1">{user?.createdAt ? formatDate(user.createdAt) : '—'}</p>
          </div>
        </CardContent>
      </Card>

      {isAdmin ? (
        <Card className="overflow-hidden">
          <CardHeader>
            <div className="flex items-center gap-2">
              <Shield className="h-4 w-4 text-blue-600" />
              <CardTitle>Team Access &amp; Roles</CardTitle>
            </div>
          </CardHeader>
          <div className="overflow-x-auto">
            <table className="w-full text-left text-sm">
              <thead className="bg-slate-50 text-xs font-medium text-slate-500 border-b border-slate-100">
                <tr>
                  <th className="px-6 py-3">User</th>
                  <th className="px-4 py-3">Role</th>
                  <th className="px-4 py-3">Status</th>
                  <th className="px-4 py-3">Joined</th>
                  <th className="px-6 py-3 text-right">Admin Actions</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {users.map((u) => (
                  <tr key={u.id}>
                    <td className="px-6 py-3.5">
                      <p className="font-medium text-slate-900">{u.fullName}</p>
                      <p className="text-xs text-slate-500">{u.email}</p>
                    </td>
                    <td className="px-4 py-3.5">
                      <Badge variant={u.role === 'Admin' ? 'info' : 'secondary'}>{u.role}</Badge>
                    </td>
                    <td className="px-4 py-3.5">
                      <Badge variant={u.isActive ? 'success' : 'danger'}>{u.isActive ? 'Active' : 'Disabled'}</Badge>
                    </td>
                    <td className="px-4 py-3.5 text-slate-500">{formatDate(u.createdAt)}</td>
                    <td className="px-6 py-3.5 text-right">
                      {u.id !== user?.id ? (
                        <div className="inline-flex gap-2">
                          <Button
                            variant="outline"
                            size="sm"
                            onClick={() =>
                              updateAccess.mutate({
                                id: u.id,
                                role: u.role === 'Admin' ? 2 : 1,
                                isActive: u.isActive,
                              })
                            }
                          >
                            Make {u.role === 'Admin' ? 'Employee' : 'Admin'}
                          </Button>
                          <Button
                            variant="outline"
                            size="sm"
                            onClick={() =>
                              updateAccess.mutate({
                                id: u.id,
                                role: u.role === 'Admin' ? 1 : 2,
                                isActive: !u.isActive,
                              })
                            }
                          >
                            {u.isActive ? 'Disable' : 'Activate'}
                          </Button>
                        </div>
                      ) : (
                        <span className="inline-flex items-center gap-1 text-xs text-slate-400">
                          <UserCheck className="h-3.5 w-3.5" /> Current session
                        </span>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </Card>
      ) : (
        <Card>
          <CardContent className="p-5 text-xs text-slate-500">
            Team role management is restricted to Administrator accounts.
          </CardContent>
        </Card>
      )}
    </div>
  )
}
