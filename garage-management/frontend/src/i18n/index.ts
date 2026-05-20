import i18n from 'i18next';
import { initReactI18next } from 'react-i18next';
import LanguageDetector from 'i18next-browser-languagedetector';

import viCommon from './locales/vi/common.json';
import viAuth from './locales/vi/auth.json';
import viCustomers from './locales/vi/customers.json';
import viVehicles from './locales/vi/vehicles.json';
import viRepairs from './locales/vi/repairs.json';
import viInventory from './locales/vi/inventory.json';
import viBilling from './locales/vi/billing.json';

import enCommon from './locales/en/common.json';
import enAuth from './locales/en/auth.json';
import enCustomers from './locales/en/customers.json';
import enVehicles from './locales/en/vehicles.json';
import enRepairs from './locales/en/repairs.json';
import enInventory from './locales/en/inventory.json';
import enBilling from './locales/en/billing.json';

i18n
  .use(LanguageDetector)
  .use(initReactI18next)
  .init({
    resources: {
      vi: {
        common: viCommon,
        auth: viAuth,
        customers: viCustomers,
        vehicles: viVehicles,
        repairs: viRepairs,
        inventory: viInventory,
        billing: viBilling,
      },
      en: {
        common: enCommon,
        auth: enAuth,
        customers: enCustomers,
        vehicles: enVehicles,
        repairs: enRepairs,
        inventory: enInventory,
        billing: enBilling,
      },
    },
    defaultNS: 'common',
    fallbackLng: 'vi',
    lng: localStorage.getItem('language') || 'vi',
    interpolation: {
      escapeValue: false,
    },
    detection: {
      order: ['localStorage', 'navigator'],
      caches: ['localStorage'],
      lookupLocalStorage: 'language',
    },
  });

export default i18n;
