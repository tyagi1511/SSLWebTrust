import React from 'react';

const apiBase = import.meta.env.VITE_API_BASE_URL as string;
const redirect = import.meta.env.VITE_OAUTH_REDIRECT_URL as string;

export const OAuthButtons: React.FC = () => {
  return (
    <div className="oauth-buttons">
      <a className="oauth-btn" href={`${apiBase}/api/auth/external/Google?redirectUri=${encodeURIComponent(redirect)}`}>Continue with Google</a>
      <a className="oauth-btn" href={`${apiBase}/api/auth/external/AzureAD?redirectUri=${encodeURIComponent(redirect)}`}>Continue with Azure AD</a>
    </div>
  );
};
