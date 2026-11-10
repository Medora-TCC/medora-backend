namespace Medora.Api.Tests.Seeding;

/// <summary>
/// Termo de Consentimento Livre e Esclarecido para Teleconsulta, versão 1.0.
/// Razão social, CNPJ, CRM da empresa, responsável técnico e encarregado de dados são fictícios (projeto de TCC).
/// Mudou o texto? Publique uma versão nova: o seed invalida o termo vigente e cria outro, e os aceites antigos
/// continuam apontando para o texto que o paciente leu.
/// </summary>
public static class TelemedicineConsentTermText
{
    public const string Title = "Termo de Consentimento Livre e Esclarecido para Teleconsulta";

    public const string Version = "1.0";

    public const string Content = """
        Publicado em 10/11/2026.

        Este termo explica como funciona a teleconsulta no Medora e pede sua autorização para que ela aconteça. Ele segue a Lei nº 14.510/2022 (Lei da Telessaúde), a Resolução CFM nº 2.314/2022 e a Lei nº 13.709/2018 (LGPD). Leia com atenção antes de aceitar.

        1. Quem somos
        O Medora é uma plataforma que conecta pacientes a médicos para consultas presenciais e teleconsultas. A plataforma é operada por Medora Saúde Digital Ltda., CNPJ 12.345.678/0001-90, inscrita no CRM-PR sob o nº 12345, com responsabilidade técnica da Dra. Mariana Costa, CRM-PR 54321. Cada consulta é realizada por um médico identificado por nome e CRM no perfil e no agendamento.

        2. O que é a teleconsulta
        A teleconsulta é um atendimento médico feito a distância, por videochamada no aplicativo. O médico conversa com você, avalia suas informações e pode emitir receitas e outros documentos digitais.

        3. Limitações do atendimento a distância
        • A teleconsulta não permite exame físico completo. Por isso, o médico pode concluir que o atendimento presencial é necessário.
        • O médico tem autonomia para recusar a teleconsulta ou interrompê-la e indicar atendimento presencial sempre que julgar necessário para sua segurança.
        • Em doenças crônicas ou de acompanhamento longo, é necessária consulta presencial com o médico assistente em intervalo não superior a 180 dias.
        • A teleconsulta não é adequada para emergências. Em caso de emergência, procure o pronto-socorro mais próximo ou ligue 192 (SAMU).

        4. Seus direitos
        • Recusar a teleconsulta e escolher o atendimento presencial, a qualquer momento.
        • Interromper a teleconsulta em andamento.
        • Revogar este consentimento a qualquer momento, sem prejuízo do atendimento presencial.
        • Receber cópia do seu prontuário, em formato digital ou impresso.
        • Acessar, corrigir e pedir a eliminação dos seus dados pessoais, nos termos da LGPD. Responderemos em até 15 dias. Alguns dados, como o prontuário, não podem ser eliminados antes do prazo legal de guarda.

        5. Como funciona a chamada e o que fazemos em caso de falha
        • A chamada é criptografada. O áudio e o vídeo da teleconsulta não são gravados nem armazenados.
        • Se a conexão estiver ruim, a qualidade do vídeo pode ser reduzida e a consulta pode continuar só por áudio. Essa continuidade depende da avaliação do médico de que é seguro prosseguir. Nesse caso, a limitação é registrada no prontuário.
        • Se a chamada não puder ser feita ou cair por falha da plataforma, você pode reagendar com prioridade ou receber o reembolso integral do valor pago.

        6. Prontuário e documentos médicos
        • Tudo o que for registrado na consulta fica no seu prontuário eletrônico, guardado por no mínimo 20 anos, como exige a Resolução CFM nº 1.821/2007.
        • Receitas e prontuários são assinados digitalmente pelo médico com certificado ICP-Brasil. Cada documento informa o nome e o CRM do médico, seus dados, data e hora, e que foi emitido por telemedicina.
        • A receita assinada é enviada para o seu e-mail cadastrado. Se a assinatura digital estiver temporariamente indisponível, a receita só será entregue depois de assinada.
        • O prontuário não é enviado por e-mail e pode ser consultado no aplicativo, com login.

        7. Seus dados pessoais e de saúde
        • Dados tratados: cadastro (nome, CPF, contato, endereço), dados de saúde informados por você ou registrados pelo médico, imagem e voz durante a chamada (somente em tempo real), dados de pagamento e registros de acesso.
        • Finalidade: realizar e registrar seu atendimento, emitir documentos médicos, processar o pagamento e cumprir obrigações legais. Seus dados de saúde não são vendidos nem usados para publicidade.
        • Com quem compartilhamos: o médico que atende você; o serviço de assinatura digital (Documenso), para assinar os documentos; o serviço de videochamada; o processador de pagamento; e autoridades, quando a lei exigir.
        • Segurança: criptografia na transmissão e no armazenamento, controle de acesso e registro de todas as ações em log de auditoria. Cada médico só vê os registros das consultas que ele mesmo realizou com você.
        • Incidentes: se houver um incidente de segurança com risco relevante a você, você e a ANPD serão comunicados.
        • Encarregado de dados (DPO): Rafael Lima, privacidade@medora.com.br.

        8. Suas responsabilidades
        • Participar da consulta em um local reservado, com boa conexão.
        • Informar dados verdadeiros e completos sobre sua saúde.
        • Não gravar a consulta sem autorização do médico.

        9. Representante legal
        Se o paciente for menor de 18 anos ou não puder consentir sozinho, este termo deve ser aceito pelo pai, mãe ou representante legal, identificado no cadastro.

        10. Aceite
        Ao marcar as opções abaixo, declaro que li e compreendi este termo, tive a oportunidade de tirar dúvidas e concordo livremente.
        • Autorizo ser atendido(a) por teleconsulta no Medora e a transmissão das minhas imagens e dados durante o atendimento, conforme este termo.
        • Autorizo o tratamento dos meus dados pessoais de saúde para as finalidades descritas na seção 7.
        """;
}
