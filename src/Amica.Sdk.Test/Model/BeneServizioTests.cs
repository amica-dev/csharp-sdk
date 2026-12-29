/*
 * Amica Cloud API
 *
 * L'Amica Cloud API fornisce accesso programmatico a tutti i dati aziendali gestiti da [Amica 20](https://gestionaleamica.com). Supporta il ciclo completo di documenti, fatture, magazzino, contabilità e anagrafiche. Per guide e documentazione completa, visitare [amica.dev](https://amica.dev/).  ## Autenticazione  Tutte le richieste API richiedono un token OAuth 2.0 Bearer valido, da includere nell'header `Authorization`:  ``` Authorization: Bearer <token> ```  ### Registra la tua app  Per integrare l'Amica Cloud API registra la tua applicazione sull'[**App Store di Amica**](https://apps.amica20.it). Al termine della registrazione ottieni una coppia di credenziali OAuth 2.0 — `client_id` e `client_secret` (il secret è mostrato **una sola volta**) — e scegli gli **scope** e il **flusso di autenticazione** desiderati.  ### Scegli il flusso  La scelta dipende da **come** la tua applicazione si autentica:  - C'è un **utente** che può accedere via browser (web app, SPA, app mobile)? → **Authorization Code con PKCE**. - È un **servizio headless** (backend, batch, integrazione server-to-server) di una **singola azienda**, senza un utente che effettua il login? → **Client Credentials**.  #### Authorization Code con PKCE  Consigliato per le app che operano per conto di un utente Amica ed è l'**unico flusso disponibile per le app pubblicate sul marketplace**. Una sola registrazione serve un numero qualsiasi di aziende: ogni utente autorizza la tua app per la propria azienda tramite la pagina di consenso dell'identity provider, e il token riceve automaticamente il contesto di quell'azienda. La tua app riceve un `code` da scambiare con un access token.  ``` GET  {identity-provider}/connect/authorize?response_type=code&client_id=<client_id>&redirect_uri=<redirect_uri>&scope=openid%20read%20write%20documenti&code_challenge=<challenge>&code_challenge_method=S256 POST {identity-provider}/connect/token      grant_type=authorization_code&code=<code>&code_verifier=<verifier>&client_id=<client_id>&client_secret=<client_secret>&redirect_uri=<redirect_uri> ```  #### Client Credentials  Per integrazioni **server-to-server** senza utente interattivo. Disponibile solo per le **app private**, non per quelle pubblicate sul marketplace. Un'app Client Credentials è **legata a una singola azienda** — quella dell'utente che la registra — e il token ne riceve automaticamente il contesto. Per servire un'azienda diversa serve una registrazione separata; se devi distribuire la stessa app a più aziende usa invece **Authorization Code**.  ``` POST {identity-provider}/connect/token Content-Type: application/x-www-form-urlencoded  grant_type=client_credentials&client_id=<client_id>&client_secret=<client_secret>&scope=comune read write documenti ```  > **Importante:** non includere lo scope `openid` (né `profile`/`email`) in questo flusso. `openid` attiva OpenID Connect — richiede un utente che effettua il login e l'emissione di un ID token — cosa che un flusso server-to-server non prevede: la richiesta viene rifiutata con l'errore `Client cannot request OpenID scopes in client credentials flow`. Indica solo gli scope di risorsa (`comune`, `magazzino`, `documenti`, `contabilita`, ed eventualmente `read`/`write`).  In entrambi i casi la risposta contiene l'`access_token` (JWT con `aud: amica-cloud`) da usare nelle chiamate successive finché non scade (`expires_in`), dopodiché va richiesto un nuovo token. Ogni token contiene uno o più **scope** che determinano le aree accessibili (vedi sotto). Dalla [API Reference](https://amica.dev) è possibile incollare un access token per provare gli endpoint direttamente dal browser.  ## Scope di autorizzazione  L'accesso agli endpoint è governato dagli scope presenti nel token OAuth:  | Scope | Descrizione | |-|-| | `comune` | Anagrafiche: contatti, indirizzi, nazioni, valute, modalità di pagamento, ecc. | | `magazzino` | Magazzino: articoli, listini, movimenti di magazzino, giacenze, distinte base. | | `contabilita` | Contabilità: registrazioni contabili, scadenze, castelletti IVA, fatture elettroniche XML. | | `documenti` | Documenti: fatture, note di credito, DDT, ordini, preventivi, proforma ed emissione. |  Una richiesta verso un endpoint non coperto dallo scope del token riceverà una risposta `403 Forbidden`.  ## Company ID  La maggior parte degli endpoint è relativa a una specifica azienda e segue il pattern:  ``` /api/v3/{companyId}/risorsa ```  Il `companyId` è l'identificativo univoco di ciascun database aziendale. Usare l'endpoint `GET /api/v3/config/Azienda` per ottenere l'elenco delle aziende disponibili.  ## Paginazione  Gli endpoint che restituiscono liste supportano la paginazione tramite query parameter:  | Parametro | Descrizione | |-|-| | `Skip` | Numero di elementi da saltare dall'inizio del set di risultati. | | `Take` | Numero di elementi da includere nella risposta. |  La risposta include due header:  | Header | Descrizione | |-|-| | `X-Read-TotalCount` | Numero totale di elementi che soddisfano il filtro corrente. | | `X-Read-Count` | Numero di elementi effettivamente restituiti nel body della risposta. |  ## Ordinamento e filtri  Gli endpoint lista accettano parametri aggiuntivi:  | Parametro | Descrizione | |-|-| | `Order` | Lista di proprietà per l'ordinamento, separate da virgola. Un segno meno (`-`) prima del nome indica ordine discendente. Es. `-RagioneSociale1,Citta`. | | `Filter` | Condizioni di ricerca: lista di espressioni separate da virgola, ciascuna formata da nome campo, operatore, valore ed eventuale connettore logico. Operatori: `$eq`, `$ne`, `$gt`, `$lt`, `$lte`, `$gte`, `$ct` (contiene), `$nct`, `$sw` (inizia con), `$ew` (finisce con). Connettori: `$and` (default, omissibile) e `$or`; le sotto-query si racchiudono tra `[]`. Es. `RagioneSociale1 $ct acme $or, Fido $gt 1000`. | | `SkipTotalCount` | Se `true`, l'header `X-Read-TotalCount` viene omesso dalla risposta: migliori prestazioni a scapito del conteggio totale. Default `false`. |  ## Espansione oggetti correlati  Gli endpoint singoli e lista supportano il parametro `Expand`. Quando fornito, gli oggetti correlati vengono inclusi inline nella risposta anziché restituiti come riferimenti. È possibile specificare espansioni multiple separate da virgola.  ## Gestione errori  L'API usa codici di stato HTTP standard e restituisce [RFC 7807](https://tools.ietf.org/html/rfc7807) Problem Details in caso di errore:  | Codice | Significato | |-|-| | `400` | Bad Request — validazione fallita o parametro obbligatorio mancante. | | `401` | Unauthorized — token mancante o scaduto. | | `403` | Forbidden — accesso negato (vedi sotto le possibili cause). | | `404` | Not Found — la risorsa richiesta non esiste. | | `409` | Conflict — conflitto di concorrenza. | | `422` | Unprocessable Entity — entità non processabile (es. token di concorrenza obsoleto). |  Un `403` può avere tre cause; nelle ultime due il campo `code` della risposta indica quale:  - il token non possiede lo scope richiesto dall'endpoint; - `code: cloud_not_active` — l'account lavora con una connessione locale e la Cloud API non espone i suoi dati. Per attivare il servizio cloud contatta l'assistenza, poi richiedi un nuovo token: lo stato del servizio è letto al rilascio del token; - `code: company_license_not_active` — la licenza dell'azienda indicata nel percorso è scaduta o non è attiva. Le altre aziende con licenza attiva restano accessibili.  Il motivo dell'errore è sempre nel campo `detail`. Ogni risposta di errore riporta inoltre `overridable`: quando vale `true`, l'errore di validazione è *forzabile* e basta ripetere la stessa richiesta aggiungendo `validationOverride=true` alla query string perché il servizio la accetti. È il caso delle anomalie formali su dati reali — la partita IVA di un fornitore estero, per esempio — che il cliente ha comunque bisogno di registrare.  ## Controllo della concorrenza  Le entità contengono una proprietà `ConcurrencyToken`. Quando si aggiorna un'entità tramite `PUT`, il token nel body della richiesta viene confrontato con il valore memorizzato. Se differiscono, viene restituito un `422 Unprocessable Entity`. Usare sempre l'ultimo token ricevuto da una risposta `GET` o `POST`. 
 *
 * The version of the OpenAPI document: 3.3.10
 * Contact: assistenza@gestionaleamica.com
 * Generated by: https://github.com/openapitools/openapi-generator.git
 */


using Xunit;

using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using Amica.Sdk.Model;
using Amica.Sdk.Client;
using System.Reflection;
using Newtonsoft.Json;

namespace Amica.Sdk.Test.Model
{
    /// <summary>
    ///  Class for testing BeneServizio
    /// </summary>
    /// <remarks>
    /// This file is automatically generated by OpenAPI Generator (https://openapi-generator.tech).
    /// Please update the test case below to test the model.
    /// </remarks>
    public class BeneServizioTests : IDisposable
    {
        // TODO uncomment below to declare an instance variable for BeneServizio
        //private BeneServizio instance;

        public BeneServizioTests()
        {
            // TODO uncomment below to create an instance of BeneServizio
            //instance = new BeneServizio();
        }

        public void Dispose()
        {
            // Cleanup when everything is done.
        }

        /// <summary>
        /// Test an instance of BeneServizio
        /// </summary>
        [Fact]
        public void BeneServizioInstanceTest()
        {
            // TODO uncomment below to test "IsType" BeneServizio
            //Assert.IsType<BeneServizio>(instance);
        }

        /// <summary>
        /// Test the property 'Id'
        /// </summary>
        [Fact]
        public void IdTest()
        {
            // TODO unit test for the property 'Id'
        }

        /// <summary>
        /// Test the property 'ConcurrencyToken'
        /// </summary>
        [Fact]
        public void ConcurrencyTokenTest()
        {
            // TODO unit test for the property 'ConcurrencyToken'
        }

        /// <summary>
        /// Test the property 'DocumentoId'
        /// </summary>
        [Fact]
        public void DocumentoIdTest()
        {
            // TODO unit test for the property 'DocumentoId'
        }

        /// <summary>
        /// Test the property 'Documento'
        /// </summary>
        [Fact]
        public void DocumentoTest()
        {
            // TODO unit test for the property 'Documento'
        }

        /// <summary>
        /// Test the property 'ArticoloId'
        /// </summary>
        [Fact]
        public void ArticoloIdTest()
        {
            // TODO unit test for the property 'ArticoloId'
        }

        /// <summary>
        /// Test the property 'Articolo'
        /// </summary>
        [Fact]
        public void ArticoloTest()
        {
            // TODO unit test for the property 'Articolo'
        }

        /// <summary>
        /// Test the property 'PrestazioneId'
        /// </summary>
        [Fact]
        public void PrestazioneIdTest()
        {
            // TODO unit test for the property 'PrestazioneId'
        }

        /// <summary>
        /// Test the property 'Prestazione'
        /// </summary>
        [Fact]
        public void PrestazioneTest()
        {
            // TODO unit test for the property 'Prestazione'
        }

        /// <summary>
        /// Test the property 'MagazzinoId'
        /// </summary>
        [Fact]
        public void MagazzinoIdTest()
        {
            // TODO unit test for the property 'MagazzinoId'
        }

        /// <summary>
        /// Test the property 'Magazzino'
        /// </summary>
        [Fact]
        public void MagazzinoTest()
        {
            // TODO unit test for the property 'Magazzino'
        }

        /// <summary>
        /// Test the property 'CausaleIvaId'
        /// </summary>
        [Fact]
        public void CausaleIvaIdTest()
        {
            // TODO unit test for the property 'CausaleIvaId'
        }

        /// <summary>
        /// Test the property 'CausaleIva'
        /// </summary>
        [Fact]
        public void CausaleIvaTest()
        {
            // TODO unit test for the property 'CausaleIva'
        }

        /// <summary>
        /// Test the property 'ListinoId'
        /// </summary>
        [Fact]
        public void ListinoIdTest()
        {
            // TODO unit test for the property 'ListinoId'
        }

        /// <summary>
        /// Test the property 'Listino'
        /// </summary>
        [Fact]
        public void ListinoTest()
        {
            // TODO unit test for the property 'Listino'
        }

        /// <summary>
        /// Test the property 'OrdineId'
        /// </summary>
        [Fact]
        public void OrdineIdTest()
        {
            // TODO unit test for the property 'OrdineId'
        }

        /// <summary>
        /// Test the property 'BeneServizioOrdineId'
        /// </summary>
        [Fact]
        public void BeneServizioOrdineIdTest()
        {
            // TODO unit test for the property 'BeneServizioOrdineId'
        }

        /// <summary>
        /// Test the property 'TagliaId'
        /// </summary>
        [Fact]
        public void TagliaIdTest()
        {
            // TODO unit test for the property 'TagliaId'
        }

        /// <summary>
        /// Test the property 'Taglia'
        /// </summary>
        [Fact]
        public void TagliaTest()
        {
            // TODO unit test for the property 'Taglia'
        }

        /// <summary>
        /// Test the property 'RitenutaFiscale'
        /// </summary>
        [Fact]
        public void RitenutaFiscaleTest()
        {
            // TODO unit test for the property 'RitenutaFiscale'
        }

        /// <summary>
        /// Test the property 'Posizione'
        /// </summary>
        [Fact]
        public void PosizioneTest()
        {
            // TODO unit test for the property 'Posizione'
        }

        /// <summary>
        /// Test the property 'Codice'
        /// </summary>
        [Fact]
        public void CodiceTest()
        {
            // TODO unit test for the property 'Codice'
        }

        /// <summary>
        /// Test the property 'Descrizione'
        /// </summary>
        [Fact]
        public void DescrizioneTest()
        {
            // TODO unit test for the property 'Descrizione'
        }

        /// <summary>
        /// Test the property 'UnitMisura'
        /// </summary>
        [Fact]
        public void UnitMisuraTest()
        {
            // TODO unit test for the property 'UnitMisura'
        }

        /// <summary>
        /// Test the property 'Quantit'
        /// </summary>
        [Fact]
        public void QuantitTest()
        {
            // TODO unit test for the property 'Quantit'
        }

        /// <summary>
        /// Test the property 'QuantitEvasa'
        /// </summary>
        [Fact]
        public void QuantitEvasaTest()
        {
            // TODO unit test for the property 'QuantitEvasa'
        }

        /// <summary>
        /// Test the property 'QuantitDaEvadere'
        /// </summary>
        [Fact]
        public void QuantitDaEvadereTest()
        {
            // TODO unit test for the property 'QuantitDaEvadere'
        }

        /// <summary>
        /// Test the property 'Sconto1'
        /// </summary>
        [Fact]
        public void Sconto1Test()
        {
            // TODO unit test for the property 'Sconto1'
        }

        /// <summary>
        /// Test the property 'Sconto2'
        /// </summary>
        [Fact]
        public void Sconto2Test()
        {
            // TODO unit test for the property 'Sconto2'
        }

        /// <summary>
        /// Test the property 'Sconto3'
        /// </summary>
        [Fact]
        public void Sconto3Test()
        {
            // TODO unit test for the property 'Sconto3'
        }

        /// <summary>
        /// Test the property 'Sconto4'
        /// </summary>
        [Fact]
        public void Sconto4Test()
        {
            // TODO unit test for the property 'Sconto4'
        }

        /// <summary>
        /// Test the property 'ScontoIncondizionato'
        /// </summary>
        [Fact]
        public void ScontoIncondizionatoTest()
        {
            // TODO unit test for the property 'ScontoIncondizionato'
        }

        /// <summary>
        /// Test the property 'ProvvigioneAgente'
        /// </summary>
        [Fact]
        public void ProvvigioneAgenteTest()
        {
            // TODO unit test for the property 'ProvvigioneAgente'
        }

        /// <summary>
        /// Test the property 'ProvvigioneCapoArea'
        /// </summary>
        [Fact]
        public void ProvvigioneCapoAreaTest()
        {
            // TODO unit test for the property 'ProvvigioneCapoArea'
        }

        /// <summary>
        /// Test the property 'PrezzoId'
        /// </summary>
        [Fact]
        public void PrezzoIdTest()
        {
            // TODO unit test for the property 'PrezzoId'
        }

        /// <summary>
        /// Test the property 'Prezzo'
        /// </summary>
        [Fact]
        public void PrezzoTest()
        {
            // TODO unit test for the property 'Prezzo'
        }

        /// <summary>
        /// Test the property 'PrezzoScontato'
        /// </summary>
        [Fact]
        public void PrezzoScontatoTest()
        {
            // TODO unit test for the property 'PrezzoScontato'
        }

        /// <summary>
        /// Test the property 'PrezzoIvato'
        /// </summary>
        [Fact]
        public void PrezzoIvatoTest()
        {
            // TODO unit test for the property 'PrezzoIvato'
        }

        /// <summary>
        /// Test the property 'Importo'
        /// </summary>
        [Fact]
        public void ImportoTest()
        {
            // TODO unit test for the property 'Importo'
        }

        /// <summary>
        /// Test the property 'ImportoIvato'
        /// </summary>
        [Fact]
        public void ImportoIvatoTest()
        {
            // TODO unit test for the property 'ImportoIvato'
        }

        /// <summary>
        /// Test the property 'DatiAggiuntivi'
        /// </summary>
        [Fact]
        public void DatiAggiuntiviTest()
        {
            // TODO unit test for the property 'DatiAggiuntivi'
        }

        /// <summary>
        /// Test the property 'Sconto'
        /// </summary>
        [Fact]
        public void ScontoTest()
        {
            // TODO unit test for the property 'Sconto'
        }
    }
}
