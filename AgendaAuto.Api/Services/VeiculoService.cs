using AgendaAuto.Api.DTOs;
using AgendaAuto.Api.Exceptions;
using AgendaAuto.Api.Models;
using AgendaAuto.Api.Repositories;
using AgendaAuto.Api.Validation;

namespace AgendaAuto.Api.Services;

public class VeiculoService : IVeiculoService
{
    private readonly IVeiculoRepository _veiculos;
    private readonly IUsuarioRepository _usuarios;
    private readonly IAgendamentoRepository _agendamentos;
    private readonly IUsuarioAtual _usuarioAtual;

    public VeiculoService(IVeiculoRepository veiculos, IUsuarioRepository usuarios,
        IAgendamentoRepository agendamentos, IUsuarioAtual usuarioAtual)
    {
        _veiculos = veiculos;
        _usuarios = usuarios;
        _agendamentos = agendamentos;
        _usuarioAtual = usuarioAtual;
    }

    public async Task<List<VeiculoRespostaDto>> ListarAsync()
    {
        // Admin vê todos; Cliente vê só os próprios.
        int? filtroDono = _usuarioAtual.EhAdmin ? null : _usuarioAtual.Id;
        var veiculos = await _veiculos.ListarAsync(filtroDono);
        return veiculos.Select(v => v.ParaDto()).ToList();
    }

    public async Task<VeiculoRespostaDto> ObterAsync(int id) =>
        (await ObterComPermissaoAsync(id)).ParaDto();

    public async Task<VeiculoRespostaDto> CriarAsync(VeiculoCriarDto dto)
    {
        // Cliente sempre cadastra para si; Admin pode informar o dono.
        var donoId = _usuarioAtual.EhAdmin && dto.UsuarioId.HasValue ? dto.UsuarioId.Value : _usuarioAtual.Id;
        var dono = await _usuarios.ObterPorIdAsync(donoId)
            ?? throw new RegraNegocioException($"Usuário {donoId} não existe.");

        var placa = PlacaAttribute.Normalizar(dto.Placa);
        ValidarAno(dto.Ano);
        if (await _veiculos.PlacaExisteAsync(placa))
            throw new ConflitoException($"Já existe um veículo com a placa {placa}.");

        var veiculo = new Veiculo
        {
            Placa = placa,
            Modelo = dto.Modelo.Trim(),
            Ano = dto.Ano,
            Quilometragem = dto.Quilometragem,
            UsuarioId = dono.Id,
            Usuario = dono
        };
        await _veiculos.AdicionarAsync(veiculo);
        return veiculo.ParaDto();
    }

    public async Task<VeiculoRespostaDto> AtualizarAsync(int id, VeiculoAtualizarDto dto)
    {
        var veiculo = await ObterComPermissaoAsync(id);

        var placa = PlacaAttribute.Normalizar(dto.Placa);
        ValidarAno(dto.Ano);
        if (await _veiculos.PlacaExisteAsync(placa, ignorarId: id))
            throw new ConflitoException($"Já existe um veículo com a placa {placa}.");

        veiculo.Placa = placa;
        veiculo.Modelo = dto.Modelo.Trim();
        veiculo.Ano = dto.Ano;
        veiculo.Quilometragem = dto.Quilometragem;
        await _veiculos.AtualizarAsync(veiculo);
        return veiculo.ParaDto();
    }

    public async Task ExcluirAsync(int id)
    {
        var veiculo = await ObterComPermissaoAsync(id);
        if (await _agendamentos.ExisteParaVeiculoAsync(id))
            throw new ConflitoException("O veículo possui agendamentos e não pode ser excluído.");
        await _veiculos.RemoverAsync(veiculo);
    }

    /// <summary>Busca o veículo e garante que o usuário atual pode acessá-lo.</summary>
    private async Task<Veiculo> ObterComPermissaoAsync(int id)
    {
        var veiculo = await _veiculos.ObterPorIdAsync(id)
            ?? throw new NaoEncontradoException($"Veículo {id} não encontrado.");
        if (!_usuarioAtual.EhAdmin && veiculo.UsuarioId != _usuarioAtual.Id)
            throw new AcessoNegadoException("Você só pode acessar os seus próprios veículos.");
        return veiculo;
    }

    private static void ValidarAno(int ano)
    {
        if (ano > DateTime.Now.Year + 1)
            throw new RegraNegocioException($"O ano do veículo não pode ser maior que {DateTime.Now.Year + 1}.");
    }
}
