import React, { useEffect, useState } from 'react';
import { useAuth } from '../auth/AuthContext';

export const ProfilePanel: React.FC = () => {
  const { fetchMe, logout } = useAuth();
  const [me, setMe] = useState<any>(null);

  useEffect(() => {
    fetchMe().then(setMe).catch(() => setMe(null));
  }, [fetchMe]);

  if (!me) return <div>Loading profile...</div>;

  return (
    <div className="profile-panel">
      <h3>Profile</h3>
      <pre>{JSON.stringify(me, null, 2)}</pre>
      <button onClick={logout}>Logout</button>
    </div>
  );
};
