/// <reference types="vite/client" />

// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

interface ImportMetaEnv {
  readonly REACT_APP_AUTHORIZED_USERS_EMAIL?: string;
  readonly REACT_APP_HEADERIMAGE?: string;
  readonly REACT_APP_HEADERTEXT?: string;
}

interface ImportMeta {
  readonly env: ImportMetaEnv;
}
